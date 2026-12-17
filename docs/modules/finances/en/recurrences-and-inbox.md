# Recurrences & Inbox

[← Back to index](../README.md) · Aggregates: `RecurringTransaction`, `PendingTransaction` · Tables: `fin010`, `fin011` · API: `/recurring-transactions`, `/pending-transactions`

---

## Business context

Two connected ideas:
- A **recurring transaction** is a template for a movement that repeats on a schedule (rent, a
  subscription, salary).
- The **inbox** is a single queue of **pending transactions** (suggestions) awaiting the user's
  decision. It is the *only* place anything automatic lands before touching the ledger (design
  decision D4) — recurrences and imports both feed it.

## Recurring transactions (`fin010`)

### Template + rule

- **Template:** destination `account_id` **XOR** `card_id`; `kind`; `amount` (NULL = variable/no
  value); `amount_is_estimate`; `description`; `payee`; system/user categories.
- **Rule** (`RecurrenceRule`): `frequency` (`daily|weekly|monthly|yearly`), `interval (>=1)`,
  `day_of_month (1..31)`, `weekday (0..6)`, `start_date`, `end_date`, `max_occurrences`.
- **Execution:** `status` (`active|paused|finished`), `auto_post`, `auto_generate` (default true),
  `next_occurrence_on` (cursor), `occurrences_count`.

### Rules & lifecycle

- **Structural fields are immutable** after creation: destination, frequency, interval, day anchors,
  and start date cannot change (keeps past occurrences consistent). Only future-facing fields
  (`end_date`, `max_occurrences`, `auto_post`, `auto_generate`) and cosmetic fields are editable via
  `UpdateTemplate`.
- **Next-occurrence math** (`NextOccurrenceAfter`): daily/weekly add days; monthly/yearly clamp
  `day_of_month` to the last valid day of the target month (e.g. the 31st in February → 28/29).
- **Termination** (`IsTerminated`): stop when `occurrences_count >= max_occurrences`, or the next
  date exceeds `end_date`. `AdvanceCursor` increments the count, moves the cursor, and flips the
  status to `finished` when terminated.
- **State machine:** `active ⇄ paused`, `active → finished`. A paused recurrence does not generate.
- `POST {id}/pause`, `POST {id}/resume`, `POST {id}/generate` (generate an occurrence on demand).

### Generation (the job)

The `RecurrenceGenerationService` job runs hourly, on each user's own day (and on demand): for each active recurrence with
occurrences inside the horizon (default 30 days), it generates a `PendingTransaction`
(source = recurrence) — or **posts directly** if `auto_post` — then advances the cursor.
**Idempotent:** the unique index `(recurring_transaction_id, occurred_on)` guarantees a given
recurrence never generates the same date twice. `auto_generate = false` opts a recurrence out of
automatic generation (it only produces occurrences on demand). See
[Jobs & Integration](jobs-and-integration.md).

## Pending transactions / the inbox (`fin011`)

A pending transaction is a proposed movement. It stays editable while `pending`; once decided the
outcome is terminal.

### Invariants

- **`original_payload` is immutable** — a JSON snapshot of the initial suggestion, never mutated.
  The editable payload lives in the regular columns; the diff between the two is always available.
- Source is `recurrence` (⇒ `recurring_transaction_id`), `import` (⇒ `import_row_id`) or `manual`
  (typed by the user through the assistant's `record_expense`: an expense on exactly one account or
  card, in its currency; or a receipt read by AI, which may have no target until the user picks one;
  approving it creates a `manual`-origin transaction linked back to it).
- Status `pending → approved | rejected` is terminal (`Approve`/`Reject` return `false` if already
  decided).

### Actions

| Action | Effect |
|---|---|
| **Edit** (`PUT {id}`) | Replaces the editable payload (`UpdatePayload`); `original_payload` untouched. Each edit audits a diff. |
| **Approve** (`POST {id}/approve`) | Creates the real `Transaction` from the current payload and links it back (`transaction_id`). Terminal. |
| **Reject** (`POST {id}/reject`) | Ends the suggestion with an optional reason. Terminal. Its attachments go back to the queue. |
| **Link to existing** (`POST {id}/link`) | Import or recurrence suggestions only. For a recurrence suggestion the transaction is also linked to that recurrence. Resolves the suggestion by pointing it at an existing transaction the user identified as the same movement — no new transaction created. Marked `rejected` + `dedup_status = matched`, reason `linked-to-existing-transaction`, records the matched transaction so the relationship is auditable. |
| **Approve batch** (`POST /approve-batch`) | Approves several at once. |
| **Bulk edit** (`POST /bulk-update`) | Applies the same description, payee, notes and/or category to several suggestions; fields not sent are kept. All or nothing: if any id is gone or already decided, nothing changes (409). MCP `finances_bulk_update_pending_transactions`. |

**Linking an existing transaction to a recurrence** (`POST /transactions/{id}/link-recurrence`, `{ recurringTransactionId }`,
MCP `finances_link_transaction_to_recurrence`): for a bill entered by hand or imported instead of generated.
The transaction's `recurring_transaction_id` is set (its origin is kept). Then the recurrence's occurrence for
the same period, meaning within half the recurrence's interval of the transaction's date, is settled so it is
not counted twice: an open suggestion of that period is resolved as this transaction; with none, the upcoming
scheduled date is skipped (the cursor advances). A transaction can belong to only one recurrence (409).
Audit: `transaction.linked-to-recurrence`, `recurring.occurrence-linked`.
| **Transfer from pending** (`POST /transfer`) | Turns a pair of inbox suggestions into a transfer pair (e.g. a `transfer-out` seen on one account's import and the `transfer-in` on another). |

### Approval details

`Approve` copies **every field from the suggestion as it currently stands** (edits already baked in):
- **Account target** → creates a posted account transaction.
- **Card target** → resolves/creates the statement (honoring `suggested_statement_id` when present,
  e.g. an imported row already matched to a cycle), creates the statement transaction, and re-syncs
  the statement total.
- The new transaction is linked back to its origin: `MarkAsImport(pending.Id)` or
  `MarkAsRecurrence(recurringId, pending.Id)`, setting `origin` accordingly — so provenance is
  traceable from either side.

Suggestions from imports carry dedup/reconciliation badges (duplicate/suspected/matched) and links
to the related transaction; see [Imports](imports.md).

### Receipts read by AI

A photo or PDF of a receipt can become a `manual` suggestion read by the user's AI (the Assistant's
Gemini key, through `IFileReading`). The model returns amount, currency, date, merchant and the card's
last four digits; the answer is validated (positive amount, a date no later than two days ahead) or the
file stays in the queue.

- **When**: always on demand (`POST /attachments/{id}/read`, MCP `finances_read_receipt`, the "Read with
  AI" button on the queue). Automatically when a receipt or invoice image/PDF reaches the queue (Telegram
  or upload) **only** if the user turned on `read_receipts_with_ai` (`fin029`, off by default, because
  the file goes to the AI provider). The Telegram bot replies with what it read.
- **Target**: the card whose active number (`fin019`) ends in the digits read, when exactly one card
  matches; otherwise no target. A suggestion with no target cannot be approved (`TargetRequired`) until
  the user picks an account or card on edit (`accountId`/`cardId` on `PUT {id}`, manual source only;
  the currency follows the target).
- **Duplicates**: a same-amount expense within ±3 days marks it `suspected` with
  `duplicate_of_transaction_id`, or `duplicate_of_pending_id` for another open suggestion. An import
  that later brings the same purchase marks the imported row against the receipt's suggestion.
- **The file**: it moves from the queue to the suggestion, then to the transaction on approval.
  Rejecting the suggestion sends it back to the queue.

### Transfer confirmation

The inbox transfer confirmation keeps its account/amount summary and seeds description/date
from the outflow suggestion. Editable labels are associated with their inputs; the date displays
DD/MM/YYYY and is submitted as YYYY-MM-DD. An incomplete pair or blank description keeps confirm
disabled. The 640 px modal has a scrolling body for narrow or short screens.

## API

| Method | Route | Purpose |
|---|---|---|
| GET / POST / PUT / DELETE | `/recurring-transactions`, `/{id}` | CRUD |
| POST | `/recurring-transactions/{id}/pause` · `/resume` · `/generate` | Control & on-demand generation |
| GET | `/pending-transactions` | Inbox (filters: source, account/card, period, status) |
| PUT | `/pending-transactions/{id}` | Edit proposal |
| POST | `/pending-transactions/{id}/approve` · `/reject` · `/link` | Decide |
| POST | `/pending-transactions/approve-batch` | Batch approve |
| POST | `/pending-transactions/bulk-update` | Same fields on several suggestions (all or nothing) |
| POST | `/pending-transactions/transfer` | Build a transfer from two suggestions |

## Audit events

`recurring.created/updated/deleted/paused/resumed/finished/occurrence-generated`;
`pending.created/edited/approved/rejected/linked`.
