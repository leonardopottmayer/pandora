# Receipt reader: spec

[Summary](README.md)

> Designed on 2026-12-16. Steps R1–R2 (§8). Decisions D1–D6 (§2) chosen by the user on 2026-12-16.
>
> Related: [Finances](../../modules/finances/README.md) · [Assistant](../../modules/assistant/README.md) ·
> [Library](../2026-12-15-library/README.md)

---

## 1. What it does

Today a photo of a receipt sent to the Telegram bot with the caption "comprovante" lands in the
Finances **attachment queue** (an attachment with no owner). The user then types the expense by hand
and files the attachment under it.

After this work, Pandora **reads the receipt with AI** and creates an expense in the **inbox** (a
pending transaction) with the receipt already attached:

- amount, date, merchant, currency and the card's last four digits come from the image;
- when the last four digits match exactly one of the user's card numbers, the card is already chosen;
  otherwise the pending expense has no account or card and the user picks one before approving;
- when a transaction or pending transaction with the same amount and a close date already exists, the
  pending expense is marked as a **possible duplicate**, so the user links it instead of approving;
- approving (or linking) moves the receipt onto the transaction, as it already does for any pending
  attachment.

Reading sends the file to the user's AI provider (Gemini). It happens **automatically only if the user
turns it on**; a manual "Read with AI" button on a queued attachment works either way.

### What it is not

- **No category suggestion** and **no line items** of an invoice. Only the fields above.
- **No new AI key.** It uses the Assistant profile the user already configured; without it, nothing is
  read.
- **No background job.** Reading runs inside the request that queued the file (a few seconds).

## 2. Decisions

| # | Decision | Chosen |
|---|---|---|
| D1 | When to read | Automatically when a receipt or invoice enters the queue, **only if the user's setting is on** (default off, because the file goes to Gemini). A manual button reads one queued attachment on demand. |
| D2 | Account or card | Match the card's last four digits against `CardNumber.LastFour`; exactly one match picks that card, otherwise no target. |
| D3 | Duplicates | Mark a possible duplicate (same amount, date within ±3 days) using the pending transaction's existing duplicate fields; the inbox already shows the warning. |
| D4 | Where the setting lives | A new Finances preferences table (`fin029_preferences`); a module's preference stays in the module. |
| D5 | Pending source | Reuse `manual`. The attached receipt already shows where it came from; no CHECK change. |
| D6 | Failure | Any reading failure (no AI profile, provider error, invalid amount or date) leaves the attachment in the queue exactly as today. |

## 3. Vocabulary

- **Queue**: Finances attachments with no transaction, pending transaction or statement (`fin017` with
  all three owners null). Fed by the Telegram bot (`FinancesFileQueue`) and by uploads in the app.
- **Inbox**: pending transactions (`fin011`) awaiting approve, reject or link.
- **Reading**: one AI call that turns an image or PDF into the fields of §5.2.

## 4. Data

### 4.1 `finances.fin029_preferences` (new)

| Column | Type | Notes |
|---|---|---|
| `user_id` | `uuid` | PK (`pk_fin029`) |
| `read_receipts_with_ai` | `boolean NOT NULL DEFAULT false` | D1 |
| `created_at`, `updated_at` | `timestamptz` | `updated_at` NULL |

No row means every default. One migration with `.up.sql` and `.down.sql`.

### 4.2 Existing tables

No change. A pending transaction with no `account_id` and no `card_id` is already allowed by `fin011`.

## 5. Backend

### 5.1 Preferences

- Entity `FinancesPreferences` (user id, `ReadReceiptsWithAi`), repository, entity config.
- `GetFinancesPreferencesQuery` → DTO with defaults when there is no row.
- `UpdateFinancesPreferencesCommand` (upsert), permission `FinancesPermissions.Preferences.Update`
  (new, granted like the other Finances permissions).
- `GET /api/v1/finances/preferences`, `PUT /api/v1/finances/preferences`.
- MCP tools `finances_get_preferences` and `finances_update_preferences`.

### 5.2 Reading with AI (Assistant)

`ITextCompletion` stays as it is. The Assistant gains a sibling port in
`Assistant.Abstractions/Text/`:

```csharp
public interface IFileReading
{
    // instruction + one file (image or PDF) → the model's text answer
    Task<Result<string>> ReadAsync(Guid userId, string instruction, string fileName,
        string contentType, byte[] content, CancellationToken ct = default);
}
```

It resolves the profile and the key like `CompleteTextCommandHandler` and sends one user message with
the file as a `ChatAttachment` (the tars `ChatMessage` already carries attachments). Temperature 0.
Check in R1 that the Gemini provider sends `application/pdf` as inline data; if it does not, images only
and PDFs stay in the queue (D6).

The instruction asks for JSON only:

```json
{ "amount": 42.90, "currency": "BRL", "date": "2026-12-15", "merchant": "Padaria X", "cardLastFour": "1234" }
```

Unknown fields are `null`.

### 5.3 `ReadReceiptCommand` (Finances)

Input: user id, attachment id. Steps:

1. Load the attachment; it must belong to the user and be **in the queue**, else `NotFound` / a
   "not queued" error.
2. Read the library file's bytes (`ILibrary`), image or PDF only.
3. Call `IFileReading`. Parse the JSON; fail (D6) when parsing fails, `amount <= 0`, the date is missing
   or more than 2 days in the future.
4. Resolve the card: card numbers of the user whose `LastFour` equals `cardLastFour`, on non-archived
   cards; exactly one distinct card → that card. Currency comes from the card; with no target, the
   read currency or `BRL`.
5. In one unit of work:
   - create the pending expense (`PendingTransaction.CreateManual`, description = merchant or
     "Recibo", occurred on = date);
   - look for a duplicate (§5.5) and record it;
   - move the attachment to the pending transaction;
   - audit `created` with `source = receipt`.
6. Return the pending transaction DTO.

Permission: `FinancesPermissions.Pending.Create`. Endpoint `POST /api/v1/finances/attachments/{id}/read`.
MCP tool `finances_read_receipt`.

### 5.4 Automatic reading

One place for both entry points (the app's upload to the queue and the Telegram queue, which goes
through the same command): `UploadAttachmentCommandHandler`, after the upload commits, when the
attachment has no owner, its kind is `receipt` or `invoice`, the file is an image or PDF and the user's
setting is on, sends `ReadReceiptCommand`. A failed reading is logged and ignored (D6); the returned
`AttachmentDto` then still shows the attachment in the queue, and on success it carries the new
`PendingTransactionId`.

The Telegram reply becomes:

- read: `📎 Lido: R$ 42,90 · Padaria X · 15/12 — está na Caixa de entrada.`
- not read: unchanged (`📎 Na fila do Finances: …`).

`IAssistantFileQueue.EnqueueAsync` returns a reply text instead of `bool` so the queue can say this
(both queues adapt).

### 5.5 Duplicates

- **Receipt first, then nothing else**: when creating the pending expense, look for a transaction with
  the same amount (±0.01) and date ±3 days (same card when there is one), else a pending transaction
  still pending with the same amount and date. Set `DuplicateOfTransactionId` or
  `DuplicateOfPendingId` and `DedupStatus = suspected`.
- **Receipt pending, then an import**: `DuplicateDetector`'s fuzzy step today only looks at
  transactions. It also looks at pending transactions with `source = manual`, still pending, same
  target; a hit becomes `suspected` with `MatchedPendingTransactionId`.

### 5.6 Gaps closed on the way

- **Approve with no target**: `ApprovePendingTransactionCommandHandler` assumes a card when there is no
  account (`pending.CardId!.Value`). Add `PendingTransactionErrors.TargetRequired` ("choose the account
  or card") before that.
- **Choosing the target**: `UpdatePendingTransactionInput` gains `AccountId` and `CardId` (at most one).
  Setting one validates it like `CreatePendingExpense` (owned, not archived) and takes its currency.
- **Reject keeps the receipt**: rejecting a pending transaction sends its attachments back to the queue
  instead of leaving them on a rejected suggestion.

## 6. Frontend

- **Finances settings**: a "Read receipts with AI" switch with the text "The image or PDF is sent to
  your AI provider (Gemini)" and a link to the Assistant settings, where the key lives. Finances does not
  read the Assistant profile (modules don't import each other); without a key, a read fails with the
  Assistant's own error, which tells the user what to set up.
- **Attachment queue** (Inbox page): a "Read with AI" button on image and PDF attachments; on success
  the attachment leaves the queue and the new pending expense shows up.
- **Inbox**: a pending transaction with no target shows an account/card picker; Approve is disabled until
  one is chosen. The "possible duplicate" warning also covers a pending duplicate.
- pt-BR and en strings.

## 7. Tests

- Unit: JSON parsing and validation; card matching (0, 1, 2 cards with the same last four).
- Integration, with a fake `IFileReading`:
  - setting off → upload stays queued; setting on → pending created with the attachment;
  - manual read with the setting off works;
  - duplicate against a transaction and against a pending;
  - import after a receipt pending marks `suspected`;
  - approve with no target fails with `TargetRequired`; after choosing a card it posts and the
    attachment moves;
  - reject sends attachments back to the queue;
  - preferences endpoints and MCP coverage.
- Migration apply → rollback → apply locally.

## 8. Steps

| Step | What |
|---|---|
| R1 | Backend: `fin029`, preferences, `IFileReading`, `ReadReceiptCommand`, automatic reading, duplicates, the §5.6 gaps, tools, tests |
| R2 | Frontend: settings switch, "Read with AI", target picker, duplicate warning; stable docs (Finances, Assistant) |
