# Recorrências e inbox

[← Voltar ao índice](README.md) · Aggregates: `RecurringTransaction`, `PendingTransaction` · Tabelas: `fin010`, `fin011` · API: `/recurring-transactions`, `/pending-transactions`

---

## Contexto de negócio

Duas ideias conectadas:
- Uma **transação recorrente** é um template de um movimento que se repete numa agenda (aluguel,
  assinatura, salário).
- O **inbox** é uma fila única de **transações pendentes** (sugestões) aguardando a decisão do
  usuário. É o *único* lugar onde algo automático cai antes de tocar o ledger (decisão de design D4) —
  recorrências e importações alimentam ele.

## Transações recorrentes (`fin010`)

### Template + regra

- **Template:** destino `account_id` **XOR** `card_id`; `kind`; `amount` (NULL = variável/sem valor);
  `amount_is_estimate`; `description`; `payee`; categorias de sistema/usuário.
- **Regra** (`RecurrenceRule`): `frequency` (`daily|weekly|monthly|yearly`), `interval (>=1)`,
  `day_of_month (1..31)`, `weekday (0..6)`, `start_date`, `end_date`, `max_occurrences`.
- **Execução:** `status` (`active|paused|finished`), `auto_post`, `auto_generate` (default true),
  `next_occurrence_on` (cursor), `occurrences_count`.

### Regras e ciclo de vida

- **Campos estruturais são imutáveis** após a criação: destino, frequência, intervalo, âncoras de dia
  e data inicial não mudam (mantém as ocorrências passadas consistentes). Só campos voltados ao futuro
  (`end_date`, `max_occurrences`, `auto_post`, `auto_generate`) e cosméticos são editáveis via
  `UpdateTemplate`.
- **Cálculo da próxima ocorrência** (`NextOccurrenceAfter`): daily/weekly somam dias; monthly/yearly
  fazem clamp de `day_of_month` para o último dia válido do mês-alvo (ex.: dia 31 em fevereiro → 28/29).
- **Término** (`IsTerminated`): para quando `occurrences_count >= max_occurrences`, ou a próxima data
  passa de `end_date`. `AdvanceCursor` incrementa a contagem, move o cursor e vira o status para
  `finished` quando terminado.
- **Máquina de estados:** `active ⇄ paused`, `active → finished`. Uma recorrência pausada não gera.
- `POST {id}/pause`, `POST {id}/resume`, `POST {id}/generate` (gera uma ocorrência sob demanda).

### Geração (o job)

O job `RecurrenceGenerationService` roda a cada hora, no dia de cada usuário (e sob demanda): para cada recorrência ativa com
ocorrências dentro do horizonte (default 30 dias), gera uma `PendingTransaction` (source = recurrence)
— ou **posta direto** se `auto_post` — e avança o cursor. **Idempotente:** o índice único
`(recurring_transaction_id, occurred_on)` garante que uma recorrência nunca gere a mesma data duas
vezes. `auto_generate = false` opta a recorrência fora da geração automática (só produz ocorrências
sob demanda). Ver [Jobs e integração](jobs-and-integration.md).

## Transações pendentes / o inbox (`fin011`)

Uma transação pendente é um movimento proposto. Fica editável enquanto `pending`; uma vez decidida, o
desfecho é terminal.

### Invariantes

- **`original_payload` é imutável** — um snapshot JSON da sugestão inicial, nunca alterado. O payload
  editável fica nas colunas normais; o diff entre os dois está sempre disponível.
- Source é `recurrence` (⇒ `recurring_transaction_id`), `import` (⇒ `import_row_id`) ou `manual`
  (digitada pelo usuário via `record_expense` do assistente: uma despesa em exatamente uma conta ou
  cartão, na moeda dele; ou um recibo lido pela IA, que pode ficar sem destino até o usuário escolher;
  aprovar cria uma transação de origem `manual` ligada a ela).
- Status `pending → approved | rejected` é terminal (`Approve`/`Reject` retornam `false` se já
  decidido).

### Ações

| Ação | Efeito |
|---|---|
| **Editar** (`PUT {id}`) | Substitui o payload editável (`UpdatePayload`); `original_payload` intacto. Cada edição audita um diff. |
| **Aprovar** (`POST {id}/approve`) | Cria a `Transaction` real a partir do payload atual e a liga de volta (`transaction_id`). Terminal. |
| **Rejeitar** (`POST {id}/reject`) | Encerra a sugestão com motivo opcional. Terminal. Os anexos dela voltam para a fila. |
| **Vincular a existente** (`POST {id}/link`) | Só sugestões de importação ou de recorrência. Numa de recorrência, a transação também fica ligada à recorrência. Resolve a sugestão apontando-a para uma transação existente que o usuário identificou como o mesmo movimento — sem criar transação nova. Marcada `rejected` + `dedup_status = matched`, motivo `linked-to-existing-transaction`, registra a transação casada para a relação ser auditável. |
| **Aprovar em lote** (`POST /approve-batch`) | Aprova várias de uma vez. |
| **Editar em massa** (`POST /bulk-update`) | Aplica a mesma descrição, favorecido, notas e/ou categoria a várias sugestões; campos não enviados ficam como estão. Tudo ou nada: se algum id sumiu ou já foi decidido, nada muda (409). MCP `finances_bulk_update_pending_transactions`. |

**Vincular um lançamento existente a uma recorrência** (`POST /transactions/{id}/link-recurrence`, `{ recurringTransactionId }`,
MCP `finances_link_transaction_to_recurrence`): para uma conta lançada à mão ou importada em vez de gerada.
O `recurring_transaction_id` da transação é preenchido (a origem dela não muda). Depois a ocorrência da
recorrência no mesmo período, ou seja, a menos de meio intervalo da data da transação, é resolvida para não
contar duas vezes: uma sugestão aberta desse período é resolvida como esta transação; sem nenhuma, a próxima
data agendada é pulada (o cursor avança). Uma transação pertence a uma recorrência só (409).
Auditoria: `transaction.linked-to-recurrence`, `recurring.occurrence-linked`.
| **Transferir do pendente** (`POST /transfer`) | Transforma um par de sugestões do inbox em um par de transferência (ex.: um `transfer-out` visto na importação de uma conta e o `transfer-in` em outra). |

### Detalhes da aprovação

`Approve` copia **cada campo da sugestão como ela está agora** (edições já embutidas):
- **Destino conta** → cria uma transação de conta postada.
- **Destino cartão** → resolve/cria a fatura (honrando `suggested_statement_id` quando presente, ex.:
  uma linha importada já casada com um ciclo), cria a transação de fatura e re-sincroniza o total.
- A nova transação é ligada de volta à origem: `MarkAsImport(pending.Id)` ou
  `MarkAsRecurrence(recurringId, pending.Id)`, setando `origin` — então a proveniência é rastreável de
  qualquer lado.

Sugestões vindas de importação carregam badges de dedup/conciliação (duplicata/suspeita/casada) e
links para a transação relacionada; ver [Importação](imports.md).

### Recibos lidos pela IA

Uma foto ou PDF de recibo pode virar uma sugestão `manual` lida pela IA do usuário (a chave Gemini do
Assistente, via `IFileReading`). O modelo devolve valor, moeda, data, estabelecimento e os quatro últimos
dígitos do cartão; a resposta é validada (valor positivo, data até dois dias à frente) ou o arquivo
continua na fila.

- **Quando**: sempre sob demanda (`POST /attachments/{id}/read`, MCP `finances_read_receipt`, o botão
  "Ler com IA" na fila). Automaticamente quando uma imagem/PDF de recibo ou nota fiscal chega na fila
  (Telegram ou envio) **só** se o usuário ligou `read_receipts_with_ai` (`fin029`, desligado por padrão,
  porque o arquivo vai ao provedor de IA). O bot do Telegram responde com o que leu.
- **Destino**: o cartão cujo número ativo (`fin019`) termina nos dígitos lidos, quando exatamente um
  cartão bate; senão, sem destino. Sugestão sem destino não pode ser aprovada (`TargetRequired`) até o
  usuário escolher conta ou cartão ao editar (`accountId`/`cardId` no `PUT {id}`, só origem manual; a
  moeda segue o destino).
- **Duplicatas**: uma despesa de mesmo valor em ±3 dias marca `suspected` com
  `duplicate_of_transaction_id`, ou `duplicate_of_pending_id` para outra sugestão aberta. Uma importação
  que depois traz a mesma compra marca a linha importada contra a sugestão do recibo.
- **O arquivo**: sai da fila para a sugestão e, na aprovação, para a transação. Rejeitar a sugestão
  devolve o arquivo à fila.

### Confirmação de transferência

A confirmação pela inbox preserva o resumo de contas/valores e preenche descrição/data pela
sugestão de saída. Os rótulos editáveis são associados aos campos; a data aparece em DD/MM/AAAA
e é enviada em YYYY-MM-DD. Par incompleto ou descrição vazia mantêm a confirmação desabilitada.
O modal de 640 px tem rolagem interna em telas estreitas ou baixas.

## API

| Método | Rota | Propósito |
|---|---|---|
| GET / POST / PUT / DELETE | `/recurring-transactions`, `/{id}` | CRUD |
| POST | `/recurring-transactions/{id}/pause` · `/resume` · `/generate` | Controle e geração sob demanda |
| GET | `/pending-transactions` | Inbox (filtros: source, conta/cartão, período, status) |
| PUT | `/pending-transactions/{id}` | Editar proposta |
| POST | `/pending-transactions/{id}/approve` · `/reject` · `/link` | Decidir |
| POST | `/pending-transactions/approve-batch` | Aprovar em lote |
| POST | `/pending-transactions/bulk-update` | Mesmos campos em várias sugestões (tudo ou nada) |
| POST | `/pending-transactions/transfer` | Montar uma transferência a partir de duas sugestões |

## Eventos de auditoria

`recurring.created/updated/deleted/paused/resumed/finished/occurrence-generated`;
`pending.created/edited/approved/rejected/linked`.
