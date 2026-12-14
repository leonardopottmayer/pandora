# Módulo Estudos

> Repetição espaçada sobre o Notes do usuário, dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: E5 construída** (tópicos, fontes do Notes, cards manuais, FSRS, Hoje e a sessão de revisão,
> MCP; geração de cards por IA a partir das páginas, rascunhos, páginas alteradas; correção por IA e
> trecho da fonte ao errar; lembrete diário e tela de configurações; árvore de tópicos com domínio,
> próximos tópicos sugeridos pela IA e página inicial no Notes). As etapas do projeto terminaram — veja o
> [projeto](../../../projects/2026-12-13-study-module/README.pt-BR.md) e a [spec](../../../projects/2026-12-13-study-module/spec.md).

Um **tópico** é algo que o usuário estuda ("Kafka"). As **fontes** dele são pastas ou páginas do Notes;
o Notes é dono do conteúdo e o Estudos só referencia. O tópico tem **cards**, e cada card volta quando o
**método de revisão** do tópico diz que está na hora. **Hoje** junta os cards do dia de todos os
tópicos, e a **sessão de revisão** mostra um por vez.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Study.*`, schema `study`, tabelas `stu001`–`stu007` e o outbox
  transacional (`study.tars_outbox_message`). O `Infrastructure` tem a varredura do lembrete.
- **Frontend:** `client-web/src/modules/study` — Hoje (`/study`), sessão de revisão
  (`/study/review?topicId=`), tópicos (`/study/topics`) e um tópico com cards e fontes
  (`/study/topics/:id`) os rascunhos do tópico (`/study/topics/:id/drafts`) e as configurações (`/study/settings`). O Ctrl K tem "Começar revisão".
- **Permissões:** `study.topics.*`, `study.cards.*`, `study.reviews.read|create`, sob a flag `study`.
  Membros recebem `study.*`.
- **Fronteira com o Notes:** `INoteStudySource` em `Notes.Abstractions`: `ReadAsync` (pasta ou página,
  com ou sem filhos, como títulos e versões das páginas) e `ReadPageTextAsync` (o texto da página, bloco
  a bloco, com os ids dos blocos). O Estudos nunca lê tabelas do Notes.
- **IA:** a geração passa pelo `ITextCompletion` (`Assistant.Abstractions`); precisa de um perfil do
  Assistente ativo e de `assistant.commands.run`, como as ações de IA do Notes.

## Pontos de extensão

| Ponto | Interface | Construído |
|---|---|---|
| Método de revisão | `IReviewScheduler` | `fsrs` (FSRS-6, pesos padrão, retenção 0,9, intervalo máximo 36 500 dias) |
| Tipo de card | `ICardKind` | `basic`, `multiple-choice`, `short-answer`, `explain` |
| Corretor | `IAnswerGrader` | `self` (sem sugestão), `exact` (escolhas; resposta curta ignorando maiúsculas, acentos e espaços), `ai` (resposta curta e explicar, pelo Assistente) |

Cada um é escolhido por uma chave; `GET /study/catalog` lista. O corretor de um card é a chave dele, senão
o padrão do tipo, senão `self`. Padrões: frente e verso `self`, múltipla escolha `exact`, resposta curta
e explicar `ai`.

## Regras

- **Hoje** conta os dias no fuso do usuário. Cards em aprendizado (respondidos hoje, vencendo antes do
  fim do dia) não têm limite; os vencidos vão pela ordem de atraso relativo ao intervalo, até o limite de
  revisões por dia do tópico; os novos, até o limite de novos por dia, descontando o que já foi feito
  hoje. Os tópicos se revezam na lista.
- **Responder** guarda a nota que o usuário escolheu; a sugestão do corretor fica ao lado, nunca é
  aplicada sozinha, e o feedback também. `check` corrige e mostra o verso sem gravar nada.
- **O corretor `ai`** manda a pergunta, a referência (resposta e grafias aceitas, ou os pontos-chave) e a
  resposta digitada para o Assistente e lê `{"rating", "feedback"}`. Resposta vazia é `again` e resposta
  curta idêntica é `good`, as duas sem chamada. Falha do provedor ou resposta ilegível nunca trava a
  revisão: o `check` volta sem sugestão, com `graderFailed: true`, e o usuário avalia sozinho.
- **No `again`**, a tela de revisão segura o card e mostra o trecho da fonte (o texto dos blocos de onde
  ele veio, com link para a página do Notes) até o usuário continuar. Card escrito à mão não tem blocos e
  mostra só o link; card sem página segue direto.
- **Desfazer** marca a última revisão do card como desfeita e refaz o agendamento com o resto.
- **Trocar o método** de um tópico reprocessa o histórico de cada card com o método novo, desde a
  criação do card; voltar ao anterior dá as mesmas datas.
- **O lembrete diário** é uma varredura que roda a cada minuto. Quando o horário do lembrete passou no
  fuso do usuário (por no máximo 30 minutos; se o servidor voltar depois disso, o dia é pulado), ela
  conta a sessão de hoje (o número da tela Hoje, com os limites) e envia `NotifyUserRequested`
  (categoria `study.reminder`, template `study.reminder.due`: "12 cards para revisar hoje" e uma linha
  por tópico) pelo outbox. Um dia sem nada para revisar não envia nada. Nos dois casos o horário fica
  registrado, então o dia é tratado uma vez só; mudar o horário limpa o registro. Canais e horário de
  silêncio são os das Notificações do usuário.
- **Os limites padrão** das configurações preenchem os limites de um tópico criado sem os seus; os
  tópicos que já existem ficam como estão.
- **Os tópicos formam uma árvore.** Um tópico pode ficar sob qualquer tópico do usuário, menos ele mesmo
  ou um abaixo dele; excluir o pai sobe os filhos para o topo. A tela Tópicos mostra a árvore com o
  **domínio** de cada tópico: a fração dos cards com intervalo de 21 dias ou mais (o "maduro" do Anki,
  para qualquer método); um tópico sem cards aparece como "A estudar", uma lacuna.
- **Próximos tópicos.** A IA olha a árvore (nomes, pais, cards, dominados) e propõe 3 a 5 tópicos:
  subtópicos de um tópico ou a partir da árvore toda. Nada é criado até o usuário escolher. A escolha
  vira um tópico sob aquele pai e, se a caixa ficar marcada, uma **página inicial**: um rascunho escrito
  pela IA (só títulos e listas), criado no Notes na pasta escolhida (por padrão a primeira pasta-fonte
  do pai, senão o espaço padrão) e adicionado como fonte do tópico. Se a página falhar, o tópico fica.
- Os horários das revisões são gravados em microssegundos (a precisão do PostgreSQL) para o
  reprocessamento ser exato.
- Uma fonte cuja pasta ou página sumiu, foi arquivada ou não é do usuário aparece como
  **indisponível**; os cards continuam.

### Geração de cards

- Uma chamada por página, que precisa estar coberta por uma fonte do tópico. Os blocos vão para o
  Assistente com os tipos pedidos, a quantidade aproximada e as perguntas que o tópico já tem; página com
  mais de 32.000 caracteres é lida em partes cortadas nos títulos (seção maior é cortada entre blocos), e a
  quantidade é dividida pelo tamanho.
- A resposta precisa ser JSON. Campos nulos são removidos; cada card é validado pelo tipo e descartado se
  for inválido, de um tipo não pedido ou repetir uma pergunta do tópico (rascunhos incluídos; sem
  diferenciar maiúsculas, espaços e pontuação).
- Os válidos viram **rascunhos** (`origin: ai`, sem agendamento): nunca entram na revisão e não recebem
  status; são aceitos (viram ativos, novos para hoje) ou descartados (apagados), em lote e tudo-ou-nada.
- Falha do provedor ou resposta ilegível não cria nada para aquela página. A tela vai página por página,
  para na primeira falha e diz qual foi; os rascunhos das anteriores ficam.
- Uma página da fonte **mudou** quando a versão atual é mais nova que a gravada em `stu006`. Gerar a
  partir dela, ou "marcar como vista", grava a versão atual. Página da qual nunca se gerou não conta como
  mudada.

Tabelas, rotas da API e ferramentas MCP: veja o [README em inglês](../README.md#data).
