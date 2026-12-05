# Metas — Plano de Produto

[Módulo Metas](README.md) · [English](../en/product-plan.md)

> **Status:** desenhado com o usuário em 2026-12-03 (protótipo clicável aprovado no mesmo dia).
> **G1, G2 e G3 estão construídas**; a G4 foi adiada pelo usuário em 2026-12-05 (sem valor por agora).

## Objetivo

Um lugar só para tudo o que o usuário quer medir: beber 3 L de água por dia, estudar 5 horas por
semana, treinar 4 vezes por semana, chegar a 78 kg até junho, investir R$ 2.000 por mês, gastar no
máximo R$ 600 por mês com delivery. Tudo isso é a mesma coisa: **um número, uma regra e um período**. O
número vem do usuário (um registro) ou, a partir da G2, de outro módulo.

## Decisões

| Tema | Decisão |
|---|---|
| Onde vive | **Módulo próprio** (Goals), que lê os outros módulos pelas portas das `Abstractions`. |
| Orçamentos do Finances | **Metas mostra os orçamentos como metas, sem cópia.** Uma meta "gastar no máximo R$ X por mês numa categoria" é um orçamento do Finances (G2). |
| Lembretes | **Channels (Telegram)**, com botões que já registram ("+500 ml"), e só enquanto a meta não foi batida (G3). |
| Primeira entrega | **G1: metas manuais** (os cinco tipos), o painel Hoje e o detalhe da meta. Depois o Finances (G2), depois lembretes e o Assistant (G3). |

## Conceitos

- **Meta**: o que se mede (o *tipo*), como se julga (*regra* e *alvo*) e em que tempo (*período* ou
  *prazo*). Uma meta é arquivada, não apagada, quando o usuário deixa de acompanhar; apagar existe para
  engano.
- **Registro**: um valor num dia, com hora e nota opcionais. Qualquer dia até hoje: esquecer de anotar
  ontem é normal.
- **Vigência do alvo**: o alvo que vale a partir de uma data. Mudar o alvo nunca muda o passado.

### Duas formas

| Forma | Comportamento | Exemplos |
|---|---|---|
| `recurring` (recorrente) | Recomeça a cada período: `day`, `week`, `month`, `quarter`, `year`. Tem ritmo, sequência e histórico por período. | 3 L de água por dia; 5 h de estudo por semana |
| `deadline` (com prazo) | Não recomeça: chegar a um valor até uma data. Mostra a tendência, a data prevista e quanto falta por mês. | Chegar a 78 kg até junho; ler 24 livros em 2027 |

### Cinco tipos

| Tipo | No período conta | Valor do registro |
|---|---|---|
| `quantity` (quantidade) | a soma | qualquer número positivo, na unidade da meta (L, páginas, km) |
| `duration` (duração) | a soma | minutos |
| `check` (sim ou não) | os dias com registro | nenhum (um registro por dia) |
| `value` (valor medido) | o último registro | qualquer número positivo (kg, %) |
| `scale` (nota) | a média | de 1 a 5 |

### Regras

| Regra | Forma | Batida quando |
|---|---|---|
| `at-least` (pelo menos) | recorrente | valor ≥ alvo |
| `at-most` (no máximo) | recorrente | valor ≤ alvo |
| `between` (entre) | recorrente | alvo ≤ valor ≤ alvo máximo |
| `reach` (chegar a) | com prazo | o valor chegou ao alvo (subindo ou descendo, a partir de onde começou) |

## Regras de negócio

| # | Regra | Por quê |
|---|---|---|
| GO-1 | Meta **recorrente** tem período e regra `at-least`, `at-most` ou `between`; meta **com prazo** tem prazo depois do início, regra `reach` e nenhum período. `between` pede alvo máximo > alvo. | As duas formas não se misturam. |
| GO-2 | Tipo, forma, regra e período **não mudam** depois de criada. Nome, unidade, cor, ícone, dias da semana, ritmo, exibição, prazo e alvo mudam. | Mudar o que se mede faria o histórico significar outra coisa. Outra meta é uma meta nova. |
| GO-3 | `check` aceita **um registro por dia**; `scale`, inteiros de 1 a 5; os outros tipos, valores > 0. Registros vão em qualquer dia até o hoje do usuário (no fuso dele). | Um dia foi feito ou não; nota é nota. |
| GO-4 | **Vigência do alvo**: mudar o alvo grava uma vigência que começa no primeiro dia do período atual da meta. Um período passado é julgado pelo alvo que valia no primeiro dia dele (o primeiro alvo, se o período é anterior a todos). | O passado fica com a meta que tinha (como o OR-6 dos orçamentos). |
| GO-5 | **Dias da semana** (só metas diárias): um dia que não conta não é batido nem perdido, e não quebra a sequência. | Metas de "segunda a sexta". |
| GO-6 | **Ritmo** (semana para cima, quando ligado): esperado = alvo × dias passados contando hoje ÷ dias do período. Só as somas (`quantity`, `duration`, `check`) têm ritmo: um último valor ou uma média não se espalha pelos dias. Meta diária não tem ritmo. Desligado, a meta só diz quanto falta. | O OR-5 dos orçamentos. Desligado serve para o que acontece de uma vez, como o aporte do dia do salário. |
| GO-7 | **Situação** do período atual. `at-least`: batida → *Batida*; no ritmo ou acima → *No ritmo*; abaixo → *Atrás do ritmo*; sem ritmo → *Em aberto*. `at-most`: acima do alvo → *Estourou*; de 80% → *Perto do limite*; acima do ritmo → *Acima do ritmo*; senão → *Dentro*. `between`: acima do máximo → *Acima da faixa*; dentro → *Na faixa*; abaixo → *Abaixo da faixa*. | As mesmas cores dos orçamentos: verde, amarelo de 80%, vermelho estourado. |
| GO-8 | **Sequência**: períodos batidos em seguida, contados para trás a partir do último período fechado, mais o atual quando já está batido (só `at-least` e `between`: um período `at-most` ainda pode estourar). Períodos antes do início da meta não contam. | Um mês `at-most` em andamento não está ganho até acabar. |
| GO-9 | **Prazo**: o início é o primeiro registro em `value` (0 nas somas); a tendência é a reta de mínimos quadrados sobre os registros (total acumulado nas somas); *Chegou*, *No ritmo* (data prevista ≤ prazo), *Atrás do prazo*, *Prazo passou* ou *Sem tendência* com menos de dois registros. `scale` não tem forma com prazo. | Peso desce, total sobe; a mesma conta serve para os dois. |

A conta dos períodos, a situação, o ritmo, a sequência e a projeção são feitos no front
(`client-web/src/modules/goals/lib/goals.ts`) a partir das metas e dos registros, como na calculadora.
O backend guarda os dados e garante GO-1 a GO-4.

## Modelo de dados (G1)

Schema `goals`, prefixo `goa`.

`goa001_goal`

| Coluna | Tipo | Nota |
|---|---|---|
| `id`, `user_id` | uuid | |
| `name` | varchar(80) | |
| `kind` | varchar(20) | `quantity`, `duration`, `check`, `value`, `scale` |
| `shape` | varchar(20) | `recurring`, `deadline` |
| `rule` | varchar(20) | `at-least`, `at-most`, `between`, `reach` |
| `period` | varchar(20) null | `day`, `week`, `month`, `quarter`, `year`; null com prazo |
| `unit` | varchar(20) null | só `quantity` e `value` |
| `color` | char(7) null | `#rrggbb` |
| `icon` | varchar(30) null | chave de um ícone do front |
| `weekdays` | smallint | bit 0 = segunda … bit 6 = domingo; 127 = todos os dias |
| `pace` | boolean | |
| `display` | varchar(20) | `ring`, `bar`, `number`, `streak` |
| `starts_on` | date | o hoje do usuário quando foi criada |
| `deadline` | date null | só metas com prazo |
| `archived_at`, `created_at`, `updated_at` | timestamptz | |

`goa002_goal_target`: `id`, `goal_id` (fk, cascade), `starts_on` date, `target` numeric(18,4),
`target_max` numeric(18,4) null; único `(goal_id, starts_on)`.

`goa003_entry`: `id`, `goal_id` (fk, cascade), `user_id`, `occurred_on` date, `occurred_at` time null,
`value` numeric(18,4), `note` varchar(200) null, `created_at`; índice `(user_id, occurred_on)`.

## API (G1)

Tudo em `api/v1/goals`, para o usuário autenticado.

| Método | Rota | O quê |
|---|---|---|
| GET | `/goals?archived=false` | As metas, cada uma com suas vigências de alvo |
| POST | `/goals` | Criar (GO-1, GO-3) |
| PUT | `/goals/{id}` | Mudar o que a GO-2 deixa; um alvo novo entra a partir de `targetFrom` (GO-4) |
| POST | `/goals/{id}/archive`, `/goals/{id}/unarchive` | |
| DELETE | `/goals/{id}` | Apaga a meta e os registros |
| GET | `/goals/entries?from=&to=&goalId=` | Registros num intervalo de datas, opcionalmente de uma meta |
| POST | `/goals/{id}/entries` | Registrar (GO-3) |
| DELETE | `/goals/{id}/entries/{entryId}` | |

Permissões: `goals.goals.{read,create,update,delete}` e `goals.entries.{read,create,delete}`, sob a
feature flag `goals`. O papel `member` do Admin ganha `goals.*` numa migration.

## Telas (G1)

- **Hoje** (`/goals`): as metas agrupadas por período (hoje, esta semana, este mês, este trimestre, este
  ano, com prazo), cada uma num cartão na exibição escolhida (anel, barra, número, sequência; um `check`
  semanal mostra os dias da semana), com botões rápidos do tipo, e um aviso quando ontem ficou em branco
  numa meta diária que conta esse dia (meta semanal não se registra todo dia, então não tem aviso).
- **Meta** (`/goals/:id`): números, o histórico em barras, calendário (metas diárias) ou tendência, o
  gráfico do prazo com a projeção, os registros do período atual (ou os últimos) com apagar, e
  "registrar em outro dia".
- **Nova / editar meta**: um modal em blocos (o que medir, a regra, o período ou prazo, como mostrar)
  com a frase ao vivo ("Pelo menos 3 L por dia, de segunda a sexta").
- **Todas as metas** (`/goals/all`): uma tabela, incluindo as arquivadas.

## G2 — Metas do Finances

> Desenhada com o usuário em 2026-12-05.

Uma meta pode ter uma **fonte**: o número vem do Finances, não de registros. O usuário escolhe a fonte
ao criar a meta, e ela preenche e trava o tipo, a forma, a regra e o período; nome, ícone, cor e exibição
continuam livres.

| Fonte | O usuário escolhe | A meta | Alvo |
|---|---|---|---|
| `manual` | — | Como na G1 | Do usuário |
| `budget` (orçamento) | Categoria e moeda de um orçamento | `quantity`, recorrente, `at-most`, mensal | **Do orçamento** (sem cópia) |
| `contributions` (aportes) | Moeda | `quantity`, recorrente `at-least` (qualquer período) ou com prazo `reach` (total acumulado) | Do usuário |
| `balance` (saldo) | Uma conta; a moeda é a dela | `value`, com prazo, `reach` | Do usuário |

### Decisões da G2

| Tema | Decisão |
|---|---|
| Fontes | As três: orçamento, aportes e saldo de conta. |
| Onde a conta é feita | **No backend.** Metas lê o Finances pela porta `IGoalSourceReader` (em `Finances.Abstractions/Ports`) e devolve registros calculados; o `lib/goals.ts` do front não muda. A G3 (lembrete "só enquanto não bateu") reaproveita. |
| Orçamentos em Metas | **O usuário escolhe** quais viram meta; a meta guarda só o vínculo. |
| Moeda | **A da fonte**: orçamento e conta já têm a sua; aportes, a escolhida. Moedas nunca se somam (GR-9). |
| Aporte | **Bruto**: só `investment-contribution`; resgate não abate. A meta é o hábito de aportar. |
| Saldo | **Uma conta** (patrimônio somado fica para depois). |

### Regras da G2

| # | Regra | Por quê |
|---|---|---|
| GO-10 | A **fonte** e o que ela aponta (categoria, moeda, conta) **não mudam** depois de criada. Uma meta com fonte **não aceita registros** e não tem dias da semana. | Como a GO-2: trocar a fonte é outra meta. |
| GO-11 | **Orçamento**: o valor de cada dia é o gasto do orçamento (OR-2, OR-3: a filha soma na mãe, estorno abate). O alvo de cada mês é o valor do orçamento naquele mês (OR-6), devolvido como vigências; um mês sem orçamento não tem alvo e a meta fica *Sem orçamento*. O ritmo é o do OR-5, que é a GO-6. | O mesmo número nas duas telas, sem cópia que envelhece. |
| GO-12 | **Aportes**: o valor de cada dia é a soma dos aportes (`investment-contribution`) na moeda, de todas as contas. | O aporte é o hábito; resgate é outra decisão. |
| GO-13 | **Saldo**: um registro por fim de mês (saldo postado no último dia) e um hoje com o total da conta (postado + posições abertas, INV-7). | O mesmo número da tela de contas hoje; o histórico mensal basta para a tendência. |
| GO-14 | Sem a permissão de leitura do Finances que a fonte usa (`finances.budgets.read`, `finances.investments.read`, `finances.accounts.read`), a meta vem com `sourceStatus = unavailable` e sem registros, sem erro. Se o orçamento ou a conta sumiu, `missing`. | Perder o acesso ao Finances não quebra a tela de Metas. |

### Modelo de dados (G2)

Migration `20261205120000-alter-table-goa001-goal-add-source`: `ALTER TABLE goa001_goal` com `source` varchar(20) not null default `'manual'`,
`source_ref` uuid null (categoria do orçamento ou conta) e `currency` char(3) null. Uma meta de
orçamento não tem linhas em `goa002`, e a combinação é garantida por `ck_goa001_source` (o alvo vem do Finances); nenhuma meta com fonte tem linhas em
`goa003`.

### API (G2)

| Método | Rota | O quê |
|---|---|---|
| GET | `/goals/sources` | As opções do formulário: orçamentos (categoria, nome, moeda, valor atual), contas (id, nome, moeda) e as moedas com aportes |
| POST | `/goals` | Aceita `source`, `sourceRef`, `currency` (GO-10); com `source = budget` o alvo é ignorado |
| GET | `/goals` | Cada meta traz `source`, `sourceRef`, `currency` e `sourceStatus` (`ok`, `unavailable`, `missing`); a de orçamento traz as vigências do orçamento em `targets` (um mês sem orçamento vem com alvo 0) |
| GET | `/goals/entries` | Junta os registros calculados das metas com fonte (`computed: true`, com `id` efêmero, sem apagar) |
| POST | `/goals/{id}/entries` | Recusa meta com fonte (`Goals.SourceHasNoEntries`) |

### Telas (G2)

- **Formulário**: o primeiro bloco é "De onde vem o número" (Eu registro, Orçamento, Aportes, Saldo de
  conta); escolher a fonte preenche e trava tipo, forma, regra e período.
- **Cartão**: etiqueta "Finanças"; o botão de registro vira "Ver no Finances"; valores na moeda.
- **Detalhe**: os registros calculados, só leitura; "Como funciona" diz de onde vem o número.

## G3 — Lembretes e Assistant

> Desenhada com o usuário em 2026-12-05.

Uma meta manual pode lembrar o usuário pelo Telegram em horários fixos, com botões que já registram, e o
Assistant registra e responde sobre as metas. Tudo reaproveita o que o Agenda já usa: a varredura em
segundo plano, o `NotifyUserRequested` com botões e o `InboundInteractionReceived` de volta.

### Decisões da G3

| Tema | Decisão |
|---|---|
| Quando lembra | **Horários fixos por meta** (10:00, 14:00, 18:00), no fuso do usuário. Intervalo ("a cada 2 h") fica de fora: é uma lista de horários. |
| Botões | Pelo tipo; quantidade e duração usam **atalhos que o usuário define por meta** (até 3), que também viram registro rápido na tela Hoje. |
| Metas do Finances | **Sem lembrete na G3**: não há o que registrar. Avisos de acompanhamento ficam para depois. |
| Assistant | **Registrar e consultar**: `log_goal_entry` e `goals_today`. Criar meta por voz fica para depois. |

### Regras da G3

| # | Regra | Por quê |
|---|---|---|
| GO-15 | Uma meta **manual** tem de 0 a 24 **horários de lembrete** (hora e minuto, no fuso do usuário). O lembrete só sai num dia que conta (GO-5), entre o início e o prazo da meta, e nunca numa meta arquivada ou com fonte (GO-10). | Lembrar é para registrar; uma meta do Finances não tem o que registrar. |
| GO-16 | O lembrete **é pulado se a meta já está feita**: `at-least` com o alvo do período batido; as outras regras (`at-most`, `between`, `reach`), com algum registro hoje. | "Só enquanto não bateu"; para um limite ou uma medida, registrar hoje já é a tarefa. |
| GO-17 | Um horário perdido (servidor parado) só sai até **30 min** depois; com vários atrasados, sai só o mais recente. Cada horário sai uma vez por dia. | Um lembrete das 10:00 às 15:00 não ajuda; três seguidos irritam. |
| GO-18 | Uma meta `quantity` ou `duration` manual tem até **3 atalhos** (valores > 0, na unidade da meta; minutos na duração). | Os valores de verdade ("um copo", "uma garrafa"). |
| GO-19 | **Botões** do lembrete: `check` → "Feito"; `scale` → 1 a 5; `quantity`/`duration` → os atalhos; `value` → nenhum (o texto pede para responder com o número, e o Assistant registra). Um toque registra no hoje do usuário (GO-3); cada botão vale uma vez (o Channels o consome). A mensagem diz quanto falta numa meta `at-least` de soma. | Um toque, sem abrir o app. |

O "feita" da GO-16 é calculado no backend só para o período atual (soma, dias ou último valor do
período); sequência e projeção continuam no front.

### Modelo de dados (G3)

Migration nova `ALTER TABLE goa001_goal`:

| Coluna | Tipo | Nota |
|---|---|---|
| `reminder_times` | time[] not null default `'{}'` | os horários (GO-15) |
| `quick_values` | numeric(18,4)[] not null default `'{}'` | os atalhos (GO-18) |
| `last_reminded_at` | timestamptz null | o horário do último lembrete enviado (GO-17) |

Migrations `20261206120000-alter-table-goa001-goal-add-reminders` e `20261206120001-create-table-goals-tars-outbox-message` (o Goals passa a publicar eventos, pelo outbox); `ck_goa001_reminders` garante até 24 horários (eram 6; subiu com `20261207120000-alter-table-goa001-goal-reminders-limit`), até 3 atalhos e nenhum dos dois numa meta com fonte.

### Backend (G3)

- **Varredura**: `GoalReminderSweepBackgroundService`, de minuto em minuto como a do Agenda, acha os
  horários vencidos (GO-15 a GO-17) e publica `NotifyUserRequested` na categoria `goals.reminder`
  (`GoalsCategories`), com template `goals.reminder.due` no `TemplateCatalog` do Channels (e-mail e
  Telegram) e os botões da GO-19.
- **Botão**: `GoalInteractionHandler` trata `InboundInteractionReceived` com dono `goals` e payload
  `goal|{id}|{valor}`; registra pelo `AddEntry`.
- A varredura fica no projeto novo `Goals.Infrastructure` (`Jobs/`), como as do Agenda.
- **Assistant** (`AssistantDomain.Goals`, ainda não compartilhado com o modelo: o resultado vai só ao usuário):
  - `log_goal_entry`: meta pelo nome (só manuais e ativas) e o valor; confirma só se o nome é ambíguo.
    Permissão `goals.entries.create`.
  - `goals_today`: as metas que contam hoje, com o valor do período e o alvo, pela query `GetToday`
    (inclui as metas do Finances). Permissão `goals.goals.read`.

### API (G3)

| Método | Rota | O quê |
|---|---|---|
| POST, PUT | `/goals`, `/goals/{id}` | Aceitam `reminderTimes` (`["10:00","14:00"]`) e `quickValues` (GO-15, GO-18); recusados numa meta com fonte |
| GET | `/goals` | Cada meta traz `reminderTimes` e `quickValues` |

### Telas (G3)

- **Formulário**: blocos "Lembretes" (até 24 horários) e "Atalhos" (até 3 valores, só `quantity` e
  `duration`); escondidos numa meta com fonte.
- **Hoje**: os atalhos viram botões ("+250 ml") no cartão, ao lado de registrar.
- **Detalhe**: "Como funciona" mostra os horários.

## Fases

| Fase | O quê | Status |
|---|---|---|
| **G1** | Metas manuais (cinco tipos, duas formas), registros, Hoje, detalhe, formulário, arquivar | Construída |
| **G2** | Metas vindas do Finances: aportes, gasto por categoria (orçamentos, sem cópia), saldo de conta; uma meta com fonte não tem registros | Construída |
| **G3** | Lembretes pelo Channels (horários, "só enquanto não bateu", botões de registro no Telegram); ferramenta do Assistant "registra 500 ml de água" | Construída |
| **G4** | Agenda (tarefas concluídas) e Notes como fontes; os cartões das metas na tela Início | Adiada |
