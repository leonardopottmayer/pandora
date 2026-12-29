# Implementation Status

[← Back to index](../README.md)

A snapshot of what is built in the codebase versus what is designed but not yet implemented. Use it
to tell the difference between "documented because it exists" and "documented as a plan".

---

## Implemented

| Area | Notes |
|---|---|
| **Module scaffold + audit** | All layered projects, `finances` schema, `fin016` audit trail wired into every mutation. |
| **Categories** | System categories (seeded, 2-level tree) + user categories CRUD (`fin002`, `fin003`). |
| **Accounts** | CRUD, types, immutable currency, archive/unarchive, opening balance (`fin001`). |
| **Ledger** | Transactions, 11 kinds incl. `statement-writeoff`, signs, status machine, derived balance, transfers (`fin008`). |
| **Cards & statements** | Card CRUD, statement lifecycle, resolver, pay, **settle (write-off)**, close, **reopen**, **move an entry to another statement**, available limit (`fin006`, `fin007`). |
| **Installments** | Manual plans only, cent split, void single/plan (`fin009`). Import-inferred plans + projections are **not** implemented — see below. |
| **Tags** | Tag CRUD + polymorphic links (`fin004`, `fin005`). |
| **Collections** | Boxes of transactions with totals per currency and spending by category; bulk add from the transactions list (`fin030`, `fin031`). See [Collections](collections.md). |
| **Attachments** | Images/PDFs on a transaction, a suggestion or a statement, typed (boleto, receipt, invoice, other); a suggestion's files move to its transaction on approval. Files shared with the Telegram assistant bot (captioned "comprovante", "boleto", "financeiro"…) wait in a queue on the inbox until filed (`fin017`, `fin018`). |
| **Receipts read by AI** | A queued receipt photo/PDF becomes a pending expense read by the user's AI: on demand, or automatically with the Finances setting on (`fin029`, off by default). Card picked by its last four digits, possible duplicates flagged; see [Receipts read by AI](recurrences-and-inbox.md#receipts-read-by-ai). |
| **Recurrences & inbox** | Recurring templates + rule engine, staging inbox, approve/reject/link/transfer-from-pending, generation job (`fin010`, `fin011`). |
| **Imports** | OFX **and** CSV, seeded bank layouts + auto-detection, three-level dedup/reconciliation, installment-marker extraction into `parsed_payload`/`ImportRow` (number/count only — no plan matching), cutoff date, retry (`fin012`–`fin014`). |
| **Reversibility** | Void, unvoid, reverse (all cases), delete guards on account/card. |
| **Audit reads** | `/audit` timeline by entity or correlation id. Responsive list with localized event descriptions, read-only details drawer, lazy entity options and complete results fetched in batches. See [Audit screen](audit-and-provenance.md#audit-screen). |
| **Investments (part 1: portfolio core)** | Asset classes (seeded + own), assets, positions per account (by unit, or one per fixed-income application), movements with their ledger entry and undo, reported values (one or many at once), current value derived from the latest value and later movements, `/investments/summary`; Investments page, position drawer and forms, positions on the account page (`fin020`–`fin025`). See [Investments](investments.md); parts 2–6 are in the [Product Plan](product-plan.md). |
| **Investments (part 2: quotes, Q1–Q3)** | Market prices shared by all users (`fin026`), a quote per asset with its class default (`fin021.quote_source/quote_symbol`), brapi (B3), CoinGecko (crypto) and PTAX (currencies), the CDI/Selic/fixed-rate curve from the latest reported value (gross), a daily job at 19:00 and the "Refresh quotes" button (15 minutes per user); the value's origin on the screens. A reported value wins on its date. IPCA+ (Q4) is not built. See [Quotes](../pt-BR/quotes.md) (pt-BR). |
| **Charts (G1–G4)** | `/analytics` sums from the ledger (spending by category with subcategories rolled into their parent, income × spending per month, the month's pace against the one before, one category's trend), saved chart views (`fin027`); a collapsible band of cards on Transactions that follows the page's filters, with a switcher per card. **G2:** the Overview screen with the KPIs (net worth, the month's spending, savings rate, next statement) and the cards; largest purchases, spending by tag, account balances, statements per month and the month's recurring purchases, each also on its own screen. **G3:** allocation (by class, institution or index), net worth month by month (accounts + investments), contributions × redemptions, income and maturities, on Investments and the Overview. **G4:** the month forecast (realized + projected to the month's end, from what is scheduled, the recurring purchases still due and the statements) and the "Expected balance" KPI, on the Overview and Accounts. See [Charts](../pt-BR/charts.md) (pt-BR). |
| **Budgets** | A monthly budget per expense category, with validity periods (`fin028`): the Budgets screen, the "This month's budgets" card on the Overview and the budget in the spending-by-category tooltip. See [Budgets](../pt-BR/budgets.md) (pt-BR). |
| **Calculator** | Front-end investment simulator (compound interest, contributions, per-lot income tax, come-cotas, goal, withdrawal, up to 3 scenarios), from typed values or the portfolio. See [Calculator](../pt-BR/calculator.md) (pt-BR). |
| **Privacy mode** | An eye button in the heading of the screens with amounts: every money value shows as `R$ ••••`, charts included; remembered in this browser. See [Charts](../pt-BR/charts.md) (pt-BR). |
| **Frontend** | React module (`client-web/src/modules/finances`) covering accounts, cards, statements, transactions, transfers, categories, tags, recurring, inbox, imports, audit. |
| **Cards list and form** | Redesigned to the screen patterns: compact responsive rows, named action menus, archive/delete confirmation, a scrolling table with fixed header on desktop, and a paired-field modal with optional details folded away. See [Cards screen](cards-and-statements.md#cards-screen). |
| **Card detail** | Header with editing, limit figures, responsive statement/installment tabs with independent preserved filters and sorting, secondary amount filters in an overlay, count footers and internal table scrolling. Statement rows open the existing detail. See [Card detail screen](cards-and-statements.md#card-detail-screen). |

Statement details now use the shared heading and figures, controlled filters with a secondary overlay, a responsive scrolling table and on-demand attachments. See [Statement detail](cards-and-statements.md#statement-detail-screen).

Transfer and statement-payment forms use paired required fields, folded optional inputs and scrolling modal bodies. Inbox transfer confirmation has associated input labels and localized dates with ISO submission.

### Additions beyond the original design

Import details use a responsive row list with parser previews, row filters, a read-only data drawer
and preserved reconciliation actions. Processing completion reloads final rows. See
[Import detail screen](imports.md#import-detail-screen).

The imports screen has a compact history with filename/status filters, destination and counters,
confirmed abort actions and a separate upload form. History loads in full and polls while files are
active. See [Imports screen](imports.md#imports-screen).

The tags screen uses a compact searchable list with row menus, confirmed deletion, theme-readable
color swatches and a live form preview with optional color clearing. See [Tags screen](categories-and-tags.md#tags-screen).

The categories screen follows the shared screen patterns, with personal/system tabs, independent
search and nature filters, hierarchical rows, row menus, a responsive form and desktop scrolling.
See [Categories screen](categories-and-tags.md#categories-screen).

The implementation evolved past the first design proposal. Notable additions:

- **`statement-writeoff`** kind + `SettleStatement` — cashless settlement of pre-Pandora statements
  at onboarding.
- **`ReopenStatement`** — reopen a closed statement to new purchases.
- **`MoveTransactionToStatement`** — move a card entry to another statement of the same card (a purchase
  typed in late, an installment that landed by its purchase date).
- **Import cutoff date** — skip rows before a date to avoid flooding the inbox at go-live.
- **Import retry** + raw-byte storage for re-parsing.
- **Layout auto-detection** (`ILayoutDetector`) for uploaded files.
- **CSV import** with per-bank layouts (originally a later phase).
- **Transfer from pending** and **link-to-existing** on the inbox.
- **`auto_generate`** flag on recurrences (opt out of automatic generation).
- `import_file.file_hash` is **informational, not unique** — deliberate re-import is allowed.

The import layouts catalog has name/bank/code search, format and destination filters, and a responsive read-only table. See [Imports](imports.md#import-layouts-screen).

## Not yet implemented (designed / planned)

| Area | Status |
|---|---|
| **Import-inferred installment plans + projections** | `InstallmentPlan` only has an `Origin.Manual` factory (`CreateManual`); approving an import suggestion with a detected installment marker creates one plain transaction, not a plan. The `import`/`projection` origin values, and the matching fields on `ImportRow`/`PendingTransaction` (`matched_installment_plan_id`, etc.), exist in the schema/domain but are unused. The `InstallmentPlan` aggregate's own doc comment calls this "phase 10". |
| **Categorization rules** (`fin015`) | Auto-categorize import suggestions ("description contains UBER → Transport"). Table and use cases not created. |
| **Reports** | Cash-flow, by-category, balance-history, and the upcoming-agenda endpoints are not implemented — only the audit timeline exists. |
| **Channels integration events** | The `Contracts` project is empty; `StatementClosed`/`StatementDueSoon`/`StatementOverdue`/`ImportCompleted`/`PendingTransactionsGenerated` are not published, and there are no Channels subscribers/templates yet. |
| **User-created import layouts** | Only system layouts are seeded; user layouts + preview endpoint are reserved for a future phase. |
| **Transaction split, goals, balance snapshots, multi-currency consolidation, open finance, multi-user households** | Future — the model leaves room without a core rewrite. |

## Known open points

1. **Duplicate heuristic calibration** — the ±2-day window and amount tolerance for suspected
   duplicates are initial guesses; calibrate against real statements (possibly make them configurable
   per user/layout).
2. **`file_content` retention** — raw bytes are kept in the DB (`bytea`); revisit moving to object
   storage or expiring after N months.
3. **Auto-post of a recurrence on a card** — whether posting straight to a statement without review
   is desirable, or a card should always go through staging.
4. **Cross-currency statement payment** — v1 records the payment in the account currency + `fx_rate`;
   revisit with multi-currency consolidation.
5. **Backfill of past installments** — when a plan is created from installment N via import, whether
   to optionally generate installments 1..N−1 (default: no).

