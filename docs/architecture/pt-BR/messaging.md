# Mensageria — Barramento de Eventos de Integração

> **Status:** Decidido. Tudo roda in-process, num deployable só. Não há broker nem workers
> separados.
> 🇺🇸 [English version](../en/messaging.md)
>
> Documento transversal: descreve uma decisão que nenhum módulo é dono sozinho.
> Módulos afetados: todos que publicam ou tratam um evento — Identity, Channels, Agenda,
> Integrations, Assistant, Communications — e todos com job em segundo plano (§3).
> Ver também: [Como o Pandora está ligado ao Tars](tars-wiring.md) para as chamadas `AddTars*` concretas por trás de tudo abaixo.

---

## 1. Onde estamos

O Tars já abstrai o transporte. `IIntegrationEventBus` é implementado por `OutboxIntegrationEventBus`
(`Pottmayer.Tars.Messaging.EntityFrameworkCore`): publicar grava uma linha na própria transação do
produtor, e um relay por banco produtor drena para os handlers in-process num escopo de DI novo. O
roteamento é feito pelo `IntegrationEventName` lógico, não pelo tipo .NET. Todo evento o declara
explicitamente, `area.nome-do-evento` (`identity.mfa-enabled`); sem isso o Tars não sobe. Ver
[tars/docs/messaging](../../../../tars/docs/messaging/overview.md) para o mecanismo em si e
[tars/docs/messaging/outbox.md](../../../../tars/docs/messaging/outbox.md) para o outbox; a fiação
específica do Pandora está em
[`OutboxRegistration.cs`](../../../backend/src/Host/Pottmayer.Pandora.Host/OutboxRegistration.cs).

Esse é o mecanismo inteiro. Um produtor publica um fato, a linha cai na tabela de outbox do banco
dele, o relay desse banco pega a linha, e os handlers registrados para aquele nome rodam. Nada
atravessa fronteira de rede.

---

## 2. A decisão: in-process, um processo só

O Pandora é um monolito modular e continua sendo. Os módulos conversam pelo barramento in-process e
por portas síncronas; nada atravessa fronteira de rede para alcançar outro módulo.

O motivo é o tamanho do problema. Isso é um sistema pessoal, com um usuário e um deploy. Um broker
compra durabilidade entre reinícios de processo e back-pressure entre máquinas — nenhum dos dois é
problema aqui — e cobra infraestrutura para rodar, um segundo caminho de entrega para manter
funcionando, e uma classe de falha (mensagem parada numa fila que ninguém olha) mais difícil de
depurar do que a exceção que ela substituiu. Os módulos que consumiriam das filas estão no mesmo
processo que os que publicam nelas.

O que isso **não** abre mão é da costura. Produtores e consumidores só conhecem o
`IIntegrationEventBus` e um nome lógico de evento. Se o formato do problema mudar, outro transporte é
uma mudança de composition root e nenhum handler se move. É isso que torna essa decisão barata de
revisitar, em vez de uma parede — ver §6.

---

## 3. Assincronia sem broker

Algum trabalho genuinamente não pode acontecer dentro da requisição que o disparou: um handler HTTP
que precisa responder rápido, ou uma tarefa que leva dezenas de segundos. A resposta é um **job no
módulo dono do trabalho**, sobre a tabela desse módulo — não uma fila na frente de outro processo.

O formato está em todo módulo que tem trabalho para fazer depois:

| Módulo | Tabela | Job |
|---|---|---|
| Identity | `idt002_stored_refresh_token` | `RefreshTokenPurgeBackgroundService` apaga refresh tokens antigos |
| Channels | `chn006_notification` | `NotificationDispatcherBackgroundService` drena o que venceu |
| Channels | `chn004_inbound_update` | `InboundUpdateRetentionBackgroundService` limpa payloads brutos antigos |
| Finances | `fin011_pending_transaction` | `RecurrenceGenerationBackgroundService` gera o que venceu |
| Finances | `fin007_card_statement` | `StatementLifecycleBackgroundService` fecha faturas na data de fechamento e marca as vencidas |
| Finances | `fin013_import_file` + `fin014_import_row` | `ImportParsingBackgroundService` processa os arquivos enviados |
| Agenda | `agd006_reminder` + `agd006x_reminder_dispatch` | `ReminderSweepBackgroundService` dispara o que venceu |
| Agenda | `agd007_alert` + `agd008_alert_dispatch` | `TaskAlertSweepBackgroundService` e `EventAlertSweepBackgroundService` disparam o que venceu |
| Goals | `goa001_goal` (`reminder_times`, `last_reminded_at`) | `GoalReminderSweepBackgroundService` envia os lembretes de metas que venceram |
| Communications | `com001_mailbox` e as tabelas de email | `MailboxSyncBackgroundService` sincroniza cada caixa e depois apara o cache de conteúdo |
| Files | `fil003_scan` | `ScanExpiryBackgroundService` aborta varreduras cujo agente sumiu |
| Career | `car012_import` → `car013_draft` | `CareerImportBackgroundService` lê com IA as importações na fila em rascunhos, marcando como falha as travadas |
| Radar | `rdr002_source`, `rdr003_topic` → `rdr004_item` + `rdr005_radar_item` | `RadarFetchBackgroundService` busca as fontes e os tópicos vencidos, deduplica e filtra o que veio |
| Radar | `rdr005_radar_item` (`new`, depois `scored`) | `RadarScoreBackgroundService` dá nota de relevância em lotes e de qualidade aos itens relevantes com IA, dentro das cotas diárias; a qualidade também põe notícias em histórias (`rdr006_story`) |
| Radar | `rdr005_radar_item` (`notified_at`, `digested_at`), `rdr007_delivery` | `RadarDeliverBackgroundService` envia os itens `now`, os resumos e os resumos do dia cuja hora chegou, pelo outbox |
| Radar | `rdr005_radar_item`, `rdr004_item` | `RadarCleanupBackgroundService` aplica a retenção uma vez por dia |

(O `TelegramLongPollingService` do Channels também é um hosted service, mas é o transporte de
entrada, não um job sobre uma tabela.)

O padrão em todos: quem chama grava uma linha durável na mesma transação da sua mudança de estado e
retorna; um `PeriodicTimer` num `BackgroundService` pega a linha num escopo novo, faz o trabalho e
registra o resultado. Retry com backoff, contador de tentativas e estado morto vivem na tabela — que
é exatamente a durabilidade que a fila ofereceria, com a diferença de que o estado é uma linha que
dá para consultar, corrigir e reprocessar na mão.

Duas regras impedem isso de virar um broker particular por módulo:

- **A tabela é do módulo que faz o trabalho**, não do que pediu. O Channels é dono da fila de
  notificações porque quem envia é ele; a Agenda é dona da varredura de alertas porque quem decide
  *quando* é ela.
- **Job não é scheduler do domínio alheio.** Ele drena o que venceu nas tabelas dele e publica fatos;
  não aceita "roda isso pra mim depois" de outro módulo.

---

## 4. Idempotência

O relay do outbox entrega **at-least-once**: um crash entre o despacho e marcar a linha como
processada reproduz o evento na próxima varredura. Handlers precisam ser idempotentes por `EventId`,
igual seriam atrás de um broker — ver
[a garantia at-least-once do relay](../../../../tars/docs/messaging/outbox.md#the-relay) para o
mecanismo. A mesma disciplina de at-least-once é necessária onde um **job reprocessa**, que é em todo
o §3.

Onde existe idempotência natural, ela resolve e nenhuma tabela extra é necessária:

- `chn006_notification` deduplica por `(correlation_id, channel)`.
- `chn004_inbound_update` tem índice único em `(provider, provider_update_id)` — reprocessar um
  update do Telegram é inofensivo por construção.
- `chn003_interaction` tem `consumed_at` — um botão age uma vez só.
- `nte015_note_capture` usa o `EventId` recebido do Channels como PK. A captura direta `/nota` salva
  recibo junto com página e histórico; reentrega não acrescenta de novo, mesmo após purgar a página.
  Recibos só guardam ids/instante e não têm FK de página de propósito. O relay serial do Channels é
  o escritor de capturas; os demais escritores mantêm a concorrência otimista do histórico do Notes.
- `agd008_alert_dispatch` tem índice único em `(alert_id, occurrence_starts_at)` — revarrer a mesma
  ocorrência não dispara em dobro.

Todas são chave natural sobre o próprio trabalho, que é a forma a preferir. Uma tabela genérica de
eventos processados é o plano B para quando não existe chave assim, e até aqui nenhum módulo precisou
de uma.

### Documento dos eventos

`/api/docs/asyncapi.json` (anônimo) descreve todos os eventos de integração num documento AsyncAPI 3.0, montado
pelo `IntegrationEventAsyncApi` do Tars (`Host/OpenApi/AsyncApiDocument.cs`): um canal por evento com nome, versão e
schema do payload no envelope do Tars, uma operação `send` para cada evento dos assemblies de contratos
(`OutboxRegistration.ContractAssemblies`) e uma `receive` para cada evento que algum módulo trata
(`IIntegrationEventHandler<T>`). Hoje tudo é in-process; o documento é o contrato que um módulo levado para um
broker manteria.

---

## 5. O que não passa pelo barramento

**Agendamento.** "Me lembre às 14:00" não é evento a ser atrasado; é uma linha com hora de
vencimento. O agendamento fica no job sobre tabela do módulo dono (o `ReminderSweepBackgroundService`,
o `TaskAlertSweepBackgroundService` e o `EventAlertSweepBackgroundService` da Agenda), que publica
**na hora em que dispara**. Lembrete é exatamente a coisa que muda de horário, e
uma linha pode ser reagendada, cancelada ou corrigida quando o usuário muda de fuso. Isso é o
princípio D3 da Agenda e o C1 do Channels, e os dois estão certos.

**Request/response.** Pedir um token válido ao Integrations, ou os bytes de um áudio ao Channels, é
uma pergunta com resposta imediata, não um fato que aconteceu. Isso é chamada de porta síncrona.

**Leitura.** Nenhum módulo replica dado de outro por evento para poder ler. Quem precisa ler chama a
porta.

---

## 6. O que foi descartado, e por quê — e o que voltou depois

Três coisas estavam planejadas aqui e foram descartadas; uma delas voltou depois, em outra forma.

**Um broker RabbitMQ** — dois topic exchanges, uma fila por consumidor lógico, uma DLX comum. Segue
descartado: os problemas que ele vinha resolver são resolvidos pelo §3 a uma fração do custo. Ack
rápido do webhook vira linha mais job, trabalho lento do Assistant vira linha mais job, e evento
perdido vira linha com contador de tentativas. O que o broker acrescenta além disso é infraestrutura
para rodar e vigiar, que esse sistema não tem volume para justificar.

**O padrão outbox — voltou, sem broker.** O raciocínio original ("sem broker não há segundo commit a
perder") estava errado: o próprio despacho não é livre de um segundo commit. Sem outbox, um produtor
que commita sua mudança de estado e depois chama `IIntegrationEventBus.PublishAsync` in-process ainda
pode falhar entre os dois passos — a mudança de estado sobrevive, o fato nunca é publicado, e nada
registra que deveria ter sido. O outbox fecha exatamente essa brecha, com ou sem broker: o
`Pottmayer.Tars.Messaging.EntityFrameworkCore` grava o evento como uma linha na *mesma transação* da
mudança de estado, e um relay (`BackgroundService`) por banco produtor drena para os handlers locais.
O Pandora adotou isso no tars 0.0.8 — ver
[`OutboxRegistration.cs`](../../../backend/src/Host/Pottmayer.Pandora.Host/OutboxRegistration.cs),
ligado a Identity, Channels, Agenda, Integrations, Assistant e Communications (os módulos que
publicam). Mecanismo completo:
[tars/docs/messaging/outbox.md](../../../../tars/docs/messaging/outbox.md). Isso **não** reintroduz um
broker nem um segundo processo — o relay roda no mesmo deployable e entrega para os mesmos handlers
in-process de antes; só o último passo do despacho mudou.

**Extração como serviço** — Assistant primeiro, Channels depois. Segue descartado como objetivo. Os
módulos mantêm as propriedades que a tornariam possível, porque essas propriedades valem por si: cada
um é dono do próprio `DbContext`, não toca schema alheio, publica contratos POCO e conversa por
portas. Isso é bom design modular, não preparação para uma separação. Vale notar que o outbox acima é
também o que os docs do próprio tars apontam como o que fica parado quando um módulo *é* extraído
depois — ver a observação em `OutboxRegistration.cs`: a troca de transporte
(`AddTarsMassTransitRabbitMq`) substitui só esse método de registro, e os contratos, produtores e
consumidores são reaproveitados como estão.

Nada disso é porta que trancou. Produtores e consumidores conhecem uma interface de barramento e um
nome lógico de evento, então no dia em que aparecer um motivo real — carga sustentada, cadência de
deploy genuinamente separada, trabalho que precisa de uma máquina que essa não é — o transporte muda
no composition root. O motivo tem que aparecer primeiro.

---

## 7. Questões em aberto

1. **Versionamento de contrato.** O `IntegrationEventName` já carrega sufixo de versão
   (`identity.account-activation.v1`). Falta a regra de quando bumpar. Menos urgente in-process, onde
   produtor e consumidores sobem juntos, mas o sufixo está nos contratos e deveria significar alguma
   coisa. Decidir quando o primeiro contrato mudar de verdade.
2. **Visibilidade de falha.** Uma exceção num handler in-process aparece no fluxo de quem chamou, o
   que é honesto mas nem sempre é onde alguém está olhando. As tabelas de job carregam `last_error` e
   estado morto; falta um lugar só que responda "o que falhou recentemente" entre os módulos.
