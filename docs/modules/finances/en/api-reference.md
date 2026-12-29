# API Reference

[← Back to index](../README.md)

Base path: **`/api/v{version}/finances`**. Every endpoint is authenticated and scoped to the token's
user. A resource owned by another user returns **404** (not 403). Controllers live in
`Presentation/Controllers`.

---

## Accounts — `/accounts`

| Method | Route | Purpose |
|---|---|---|
| GET | `/accounts` | List (filter archived) |
| GET | `/accounts/{id}` | Detail |
| POST | `/accounts` | Create (optional opening balance) |
| PUT | `/accounts/{id}` | Update |
| DELETE | `/accounts/{id}` | Delete (only if no history) |
| POST | `/accounts/{id}/archive` · `/unarchive` | Archive / unarchive |
| GET | `/accounts/{id}/balance` | Posted + projected balance |
| GET | `/accounts/{id}/transactions` | Account statement |
| PUT | `/accounts/{id}/tags` | Replace tag set |

## Cards — `/cards`

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/cards`, `/cards/{id}` (GET) | List / create / detail |
| PUT / DELETE | `/cards/{id}` | Update / delete (only if no history) |
| POST | `/cards/{id}/archive` · `/unarchive` | Archive / unarchive |
| GET | `/cards/{id}/statements` | Statements |
| GET | `/cards/{id}/installment-plans` | Installment plans |
| GET | `/cards/{id}/available-limit` | Limit − unpaid statements |
| PUT | `/cards/{id}/tags` | Replace tag set |
| POST | `/cards/{id}/numbers` | Add a physical or virtual number |
| PUT / DELETE | `/cards/{id}/numbers/{numberId}` | Edit / remove (archives when a transaction used it) |

## Investments — `/asset-classes`, `/assets`, `/positions`, `/investments`

See [Investments](investments.md). Permissions `finances.investments.*`.

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/asset-classes` | List (system + own) / create |
| PUT | `/asset-classes/{id}` | Rename (own only) |
| POST | `/asset-classes/{id}/archive` · `/unarchive` | Own only |
| GET / POST | `/assets` | List (`search`, `classId`) / create; `quoteSource` (`brapi`, `coingecko`, `ptax`, `none`) + `quoteSymbol`, omitted = the class default |
| PUT | `/assets/{id}` | Edit (class and currency fixed) |
| POST | `/assets/{id}/archive` · `/unarchive` | Archived: no new positions |
| GET | `/positions` | List (`accountId`, `classId`, `includeClosed`) with current value |
| GET | `/positions/{id}` | Detail: position, movements, reported values |
| POST | `/positions` | Create with the first movement (`opening` or `buy`) |
| POST | `/positions/{id}/movements` | Add a movement (and its ledger entry) |
| DELETE | `/positions/{id}/movements/latest` | Undo the latest movement; `false` = the position is gone |
| POST | `/positions/{id}/valuations` | Report a value at a date (same date replaces) |
| POST | `/positions/valuations` | Report many values on one date |
| GET | `/investments/summary` | Totals per currency, by class, by account; next maturities |
| POST | `/investments/refresh-quotes` | Fetch quotes and CDI/Selic now and write the generated values; once per 15 minutes per user (MCP `finances_refresh_quotes`) |

## Statements — `/statements`

| Method | Route | Purpose |
|---|---|---|
| GET | `/statements/{id}` | Detail + entries |
| POST | `/statements/{id}/pay` | Pay from an account |
| POST | `/statements/{id}/settle` | Cashless write-off (onboarding) |
| POST | `/statements/{id}/close` | Manual close |
| POST | `/statements/{id}/reopen` | Reopen to new purchases |
| PUT | `/statements/{id}/tags` | Replace tag set |

## Transactions — `/transactions`

| Method | Route | Purpose |
|---|---|---|
| GET | `/transactions` | List (rich filters) |
| GET | `/transactions/{id}` | Detail |
| POST | `/transactions` | Create (account/card; `installments`) |
| POST | `/transactions/transfer` | Create a transfer pair |
| PUT | `/transactions/{id}` | Edit cosmetic fields |
| POST | `/transactions/{id}/post` | Post a scheduled entry |
| POST | `/transactions/{id}/void` · `/unvoid` · `/reverse` | Cancel / restore / reverse |
| POST | `/transactions/{id}/move-to-statement` | Move a card entry to another statement of the card |
| POST | `/transactions/{id}/link-recurrence` | Make an existing transaction a recurrence's occurrence for its period |
| PUT | `/transactions/{id}/tags` | Replace tag set |
| GET / PUT | `/transactions/{id}/collections` | Collection ids of the transaction / replace them |

## Installment plans — `/installment-plans`

| Method | Route | Purpose |
|---|---|---|
| GET | `/installment-plans/{id}` | Plan detail |

## Categories

| Method | Route | Purpose |
|---|---|---|
| GET | `/categories/system` | System category tree |
| GET / POST | `/categories`, `/categories` | User categories: list / create |
| PUT | `/categories/{id}` | Update |
| POST | `/categories/{id}/activate` · `/deactivate` | Activate / deactivate |

## Tags — `/tags`

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/tags` | List / create |
| PUT / DELETE | `/tags/{id}` | Update / delete |
| GET | `/tags/{id}/links` | Links of a tag |
| GET | `/tags/entities/{entityType}/{entityId}` | Tag ids on one entity |
| POST | `/tags/{id}/links` | Add a link |
| DELETE | `/tags/{id}/links/{entityType}/{entityId}` | Remove a link |

## Collections — `/collections`

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/collections` | List with totals / create |
| GET / PUT / DELETE | `/collections/{id}` | Detail with totals / update / delete |
| POST | `/collections/{id}/transactions` | Add transactions in bulk |
| POST | `/collections/{id}/transactions/remove` | Remove transactions in bulk |

See [Collections](collections.md).

## Recurring transactions — `/recurring-transactions`

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/recurring-transactions`, `/{id}` (GET) | List / create / detail |
| PUT / DELETE | `/recurring-transactions/{id}` | Update / delete |
| POST | `/recurring-transactions/{id}/pause` · `/resume` · `/generate` | Control / on-demand generation |

## Pending transactions (inbox) — `/pending-transactions`

| Method | Route | Purpose |
|---|---|---|
| GET | `/pending-transactions` | Inbox (filters) |
| PUT | `/pending-transactions/{id}` | Edit proposal; a manual one with no target also takes `accountId` or `cardId` |
| POST | `/pending-transactions/{id}/approve` · `/reject` · `/link` | Decide |
| POST | `/pending-transactions/approve-batch` | Batch approve |
| POST | `/pending-transactions/bulk-update` | Same fields on several suggestions (all or nothing) |
| POST | `/pending-transactions/transfer` | Build a transfer from two suggestions |

## Attachments — `/attachments`

| Method | Route | Purpose |
|---|---|---|
| GET | `/attachments?transactionId=` · `?pendingTransactionId=` · `?cardStatementId=` · `?queued=true` | One owner's attachments, or the queue, oldest first |
| POST | `/attachments` | `multipart/form-data`: `file` (image, PDF or an `.xlsx`/`.ofx`/`.csv`/`.txt` document, ≤ 25 MB), `kind`, and at most one of `transactionId` · `pendingTransactionId` · `cardStatementId` (none queues it) |
| POST | `/attachments/from-library` | `{ libraryFileId, kind, transactionId? · pendingTransactionId? · cardStatementId? }`: attaches a file already in the library, without a copy (none queues it); 404 if the file is not the user's |
| POST | `/attachments/{id}/assign` | Files a queued attachment: `{ transactionId }` · `{ pendingTransactionId }` · `{ cardStatementId }`; 409 if it already has an owner |
| POST | `/attachments/{id}/read` | Reads a queued image/PDF receipt with the user's AI into a pending expense that takes the file ([Receipts read by AI](recurrences-and-inbox.md#receipts-read-by-ai)); 400 `ReceiptUnreadable` keeps it queued |
| GET | `/attachments/{id}` | The library file's bytes, inline, with its content type and name |
| DELETE | `/attachments/{id}` | Remove the attachment; the file stays in the library |

Lists of transactions and pending transactions carry `attachmentCount`.

## Imports — `/imports`

| Method | Route | Purpose |
|---|---|---|
| POST | `/imports` | Upload (multipart) |
| GET | `/imports` · `/imports/{id}` | List / status + counters |
| GET | `/imports/{id}/rows` | Rows (raw + dedup) |
| POST | `/imports/{id}/abort` · `/retry` | Discard / re-run parsing |

## Import layouts — `/import-layouts`

| Method | Route | Purpose |
|---|---|---|
| GET | `/import-layouts` | System layouts |

## Charts — `/analytics`

See [Charts](../pt-BR/charts.md) (pt-BR). Permissions `finances.analytics.read` and `finances.analytics.update`.
Only `posted` entries in one currency (`currency`, default BRL); spending = `expense` − `refund`, income =
`income`. All take `accountIds`, `cardIds` and (except `/spending/monthly`) `categoryIds`; a category brings
its children.

| Method | Route | Purpose |
|---|---|---|
| GET | `/analytics/spending?from=&to=&parentId=` | Spending per root category; with `parentId`, per its children |
| GET | `/analytics/spending/pace?month=` | Spending accumulated day by day in the month and the one before |
| GET | `/analytics/spending/monthly?categoryId=&until=&months=12` | One category's spending per month, with the average |
| GET | `/analytics/cash-flow?until=&months=12` | Income and spending per month |
| GET | `/analytics/spending/tags?from=&to=` | Spending per tag; a purchase with two tags counts in both |
| GET | `/analytics/top-expenses?from=&to=&limit=10` | The period's largest purchases (`limit` 1 to 50) |
| GET | `/analytics/balances?until=&months=12` | Each account's balance at the end of each month |
| GET | `/analytics/statements?until=&months=12` | Each statement's total per reference month, with its status |
| GET | `/analytics/recurring?month=` | How much of the month is committed to recurring purchases and how much was posted |
| GET | `/analytics/kpis?month=&today=` | Net worth, the month's spending and the previous month's up to the same day, income, next statement |
| GET | `/analytics/forecast?month=&today=` | The accounts' month forecast: realized up to today, projected to the end and the items still to come (scheduled, recurring, statements) |
| GET | `/analytics/net-worth?until=&months=12` | At each month's end: the accounts' balance and the investments' value |
| GET | `/analytics/investments/flows?until=&months=12` | Per month: contributions, redemptions and income (net) |
| GET | `/analytics/views` | The chosen view and collapsed state of each card |
| PUT | `/analytics/views/{cardKey}` | Saves `view` and/or `collapsed` (a null part stays as it was) |

## Preferences — `/preferences`

| Method | Route | Purpose |
|---|---|---|
| GET | `/preferences` | `{ readReceiptsWithAi }`; the defaults when never saved |
| PUT | `/preferences` | Saves them (MCP `finances_get_preferences` / `finances_update_preferences`) |

## Budgets — `/budgets`

See [Budgets](../pt-BR/budgets.md) (pt-BR). Permissions `finances.budgets.read` and `finances.budgets.update`.

| Method | Route | Description |
|---|---|---|
| GET | `/budgets?month=&today=&currency=BRL` | The month's budgets: per category, budgeted, spent, the even pace up to today; and the total, which does not count a child twice when its parent has a budget |
| PUT | `/budgets/{categoryId}?currency=BRL` | Body `{ month, amount }`: the value holds from the month on; a null `amount` removes it from then on |

## Audit — `/audit`

| Method | Route | Purpose |
|---|---|---|
| GET | `/audit?entityType=&entityId=` | Entity timeline |
| GET | `/audit?correlationId=` | Everything from one operation |
