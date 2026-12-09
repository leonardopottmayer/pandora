# OData (P3): spec

[Summary](README.md) · [Português](spec.pt-BR.md)

## 1. Goal

All of the user's Pandora data readable through OData, for two audiences:

- **Reports**: Excel and Power BI connect with an API key and build their own dashboards (spending by
  category over the years, goals, tasks done per month).
- **Free queries**: agents and scripts filter, select and expand (`$filter`, `$select`, `$orderby`,
  `$expand`) without a tool or an endpoint per question.

Read only. Writing stays in the REST API and MCP, where the rules are. P3 of the MCP track.

## 2. Scope

In: every module with user data except the ones below, in read-only entity sets shaped for reading
(flat records with readable names), never the raw tables.

Out:

- **Secrets, never exposed**: the connected accounts' credentials (encrypted OAuth tokens, IMAP
  passwords), Telegram link tokens, the OAuth state, any hash.
- **Technical tables**: the outbox, dispatch bookkeeping (`agd006x`, `agd008`), inbound update dedup
  (`chn004`), render caches (`nte009`, `nte014`).
- **Identity, Admin and the Assistant**: not user data in this sense (accounts, permissions, chat).
  Files: postponed, as in MCP.
- **Links between modules**: each module exposes only its own sets; crossing modules is the report's
  job.
- **Writing**, recurring events expanded into occurrences, and Power BI Service scheduled refresh (needs
  [internet exposure](../2026-12-06-internet-exposure/README.md), paused).

## 3. Decisions

| Topic | Decision |
|---|---|
| Where | Inside the current backend, under `/api/odata/{module}` (for example `/api/odata/finances/Transactions`). The `/api` proxy rule in nginx and Vite already covers it. |
| Library | `Microsoft.AspNetCore.OData` over the `IQueryable` each module builds from Tars' `IRelationalRepository.Queryable()`, projected to its read records; EF turns the query into SQL. |
| Permission per set | Each entity set requires the module's existing read permission for that subject (the same as its REST `GET` and MCP `list_` tool). No per-table permissions: a set is a subject. |
| `$expand` | Expanding into another set also requires that set's read permission; missing it is an error (403 with the permission), never a silently empty navigation. |
| Using OData at all | New permission `identity.odata.read`, in the default role. Admin denies it for a user or role with the existing per-action deny. A key uses OData only if it holds it (keys that follow the owner get it from the owner). |
| Kill switch | A global Admin feature flag turns OData off for everyone. |
| Key transport | Header `X-Api-Key` everywhere; **Basic auth with the key as password** (any user name) accepted only under `/api/odata`, for Excel and Power BI's standard OData screen. A key in the query string is refused. |
| Limits | Page size at most 1,000 rows with a next link (Power BI follows it), `$expand` at most 2 levels deep, 30 s per query; all configurable. |
| Binary content | Attachment and media bytes only as a media resource (`/Attachments({id})/$value`), never inside a feed. |
| Tars | New package `Pottmayer.Tars.Web.OData`: wiring of the library with the limits as safe defaults, and the `$expand` permission check. The Basic-with-key option goes into Tars' existing API key scheme, enabled per path. |

## 4. Entity sets

Names are plural PascalCase. Every set is filtered by the user (`UserId`) before any query option runs.
Each step checks its list against the module's tables and tools and records changes in the README.

### Finances (pilot)

| Set | Permission | Notes |
|---|---|---|
| Accounts | `finances.accounts.read` | |
| Cards, CardNumbers | `finances.cards.read` | Card numbers are the last four digits only. |
| Statements | `finances.statements.read` | |
| Transactions | `finances.transactions.read` | Account, category and card number by name and id; installment number and count; tags as a collection. |
| InstallmentPlans | `finances.transactions.read` | |
| PendingTransactions | `finances.pending.read` | The inbox. |
| Recurrences | `finances.recurrences.read` | |
| Categories, Tags | `finances.categories.read`, `finances.tags.read` | System and user categories in one set, with a `system` flag. |
| Budgets | `finances.budgets.read` | |
| AssetClasses, Assets, Positions, PositionMovements, PositionValuations | `finances.investments.read` | |
| Attachments | `finances.attachments.read` | Metadata; bytes through `$value`. |
| ImportFiles, ImportRows, ImportLayouts | `finances.imports.read` | |
| ChartViews | `finances.analytics.read` | |
| AuditEvents | `finances.audit.read` | |

### Goals

| Set | Permission |
|---|---|
| Goals (with the current target), GoalTargets | `goals.goals.read` |
| Entries | `goals.entries.read` |

### Agenda

| Set | Permission | Notes |
|---|---|---|
| Calendars, CalendarBindings, SyncConflicts | `agenda.calendars.read` | Google sync state without credentials. |
| Events, EventOverrides, EventLinks | `agenda.events.read` | Recurring events as series plus their overrides. |
| Reminders | `agenda.reminders.read` | |
| TaskLists, TaskListBindings | `agenda.lists.read` | |
| Tasks, TaskLinks | `agenda.tasks.read` | |
| Alerts | `agenda.alerts.read` | |
| Preferences | `agenda.preferences.read` | |

### Notes

| Set | Permission | Notes |
|---|---|---|
| Spaces | `notes.spaces.read` | |
| Folders | `notes.folders.read` | |
| Pages | `notes.pages.read` | Metadata plus the content as plain text and as the blocks JSON. |
| PageVersions, PageLinks, PageComments, DailyNotes, Captures | `notes.pages.read` | |
| Tags, PageTags | `notes.tags.read` | |
| MediaFolders, Media, PageMedia | `notes.media.read` | Bytes through `$value`. |
| Preferences | `notes.preferences.read` | |

### Communications

| Set | Permission | Notes |
|---|---|---|
| Mailboxes | `communications.mailboxes.read` | Without credentials. |
| Labels, MessageLabels | `communications.labels.read` | |
| Messages | `communications.messages.read` | Headers, plus the body as text and HTML. |
| Rules | `communications.rules.read` | |

### Channels

| Set | Permission | Notes |
|---|---|---|
| Channels | `channels.channels.read` | Without link tokens. |
| Notifications, Interactions, NotificationPreferences, Settings | `channels.notifications.read` | |

### Integrations

| Set | Permission | Notes |
|---|---|---|
| Accounts | `integrations.accounts.read` | Provider, label, status, scopes, dates; never credentials. |
| Events | `integrations.accounts.read` | The integration event log. |

## 5. Shape of a module

Each module adds, in its Presentation, its OData controllers and an `Add<Module>OData()` that registers
its entity sets in the module's EDM model, like `Add<Module>McpTools()`. The read records live with the
module; the query that builds each set goes through the module's own repositories. A module never reads
another module's tables.

A coverage test lists every module with OData and checks each set declares a read permission.

## 6. Steps

| Step | What | Done when |
|---|---|---|
| O0 | Tars: `Pottmayer.Tars.Web.OData` (limits, `$expand` check) and Basic-with-key in the API key scheme; release | Tars tests pass; version published |
| O1 | Pandora infra (permission `identity.odata.read`, flag, routes, Basic on `/api/odata`, coverage test) and Finances | Integration tests: set permission, `$expand` permission, limits, Basic, flag off, key without `identity.odata.read`. Excel and Power BI Desktop read Transactions on the home network |
| O2 | Goals | Integration tests per set |
| O3 | Agenda | Same |
| O4 | Notes | Same, plus a media `$value` |
| O5 | Communications | Same |
| O6 | Channels and Integrations | Same, plus a test that no secret column appears in the metadata |
| O7 | Projects (its queries, [ADR 0006](../2026-12-06-projects-module/adr/0006-queries.md)) and Whiteboards (boards, and the items read out of each board's document as flat rows: board, type, shape, plain text, position) | Integration tests per set; Claude Code draws a diagram on a board in staging and reads it back through OData |
| O8 | Stable docs | See §8 |

## 7. Testing

- Integration tests through HTTP with real keys, as in MCP: one per rule (permission, expand, limits,
  Basic only under `/api/odata`, query-string key refused, flag, the `identity.odata.read` deny).
- `$metadata` is checked for secret columns (O6).
- Excel and Power BI Desktop by hand in O1; the result is recorded in the README.

## 8. Stable docs to update

- New architecture doc `docs/architecture/{en,pt-BR}/odata.md`: what is exposed, permissions, limits,
  how to connect Excel and Power BI.
- [API keys](../../modules/identity/en/api-keys.md): `identity.odata.read`, Basic under `/api/odata`.
- [How Pandora is wired to Tars](../../architecture/en/tars-wiring.md): the new package.
- [Documentation index](../../README.md) and each module's docs where they list their surfaces.
- This project's README and the [projects index](../README.md).
