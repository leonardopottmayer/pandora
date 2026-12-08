# Projects module: development status and handoff

> Written on 2026-12-07, when work paused after J5; updated the same day after J6. It is the starting point for any session that picks the work up
> without the previous chat history. Read it first, then the [spec](spec.md) and the [ADRs](adr/).

## 1. Where things stand

| Item | State |
|---|---|
| Branch | `feat/projects-module` (local only: **nothing pushed, no PR**) |
| Built | J1, J2, J3, J4, J5, J6 |
| Next | Nothing planned: the module shipped after the J7 Assistant and the screens redesign; Agenda and Notes are [future ideas](../../modules/projects/en/implementation-status.md#future-ideas) |
| Migrations | J1–J6 and `prj026` applied **only on the local DB**; staging and prod receive them at release time |
| Last commit | the screens redesign (`619de7e7`), then the release docs |

### Commits per step

| Step | Commits | What it built |
|---|---|---|
| J1 | `43effbee` | Projects, members, backlog levels, item types, states, items, hierarchy, history, MCP base |
| J2 | `5c6a4d75` (contract), `5b26999e`, `9c3bfc7a`, `149aa60d` (agent branches), `364c1878` (finish) | Custom fields (field engine), form layout, workflow rules, type editor |
| J3 | `3216e419` (backend), `4b8302e1` (frontend), `40b6479d` (finish) | Kanban boards: columns grouped and mapped to states, card moves with optional reason, `board:` history |
| J4 | `9fa89a04` (backend), `e34b3bc8` (frontend), `02998504`, `e2199aed` (merges), `5cabe60c` (docs, ADR 0005) | Backlog rank, sprints (iterations with dates), capacity, sprint board, start/close |
| J5 | `8d15a1d7` (items), `6ce3ca8c`, `5602a695`, `ce912489` (queries), `fd5fbcb3` (frontend), `ab57ccf5`, `c5326986` (merges), `d3a16114` (finish) | Links, areas, releases, query language and builder, saved queries, bulk edit, board filter and style rules |
| J6 | `c714a85a` (contract, ADR 0007), then one commit for the whole step | Reports from the history, query charts, dashboards, roadmap |
| Key rename | `b287f089` | The project key can change; old keys stay aliases (`prj026`, ADR 0008) |
| J7 Assistant | one commit (contract in `contracts/j7-assistant-contract.md`) | Assistant tools to create, list, change and comment on work items |

`5602a695` is a merge that does not build on its own; the commits after it do.

### How each step was verified

Every step passed: backend build, unit tests, integration tests (Testcontainers), `migris apply` → `rollback` →
`apply` on the local DB, frontend lint + typecheck + vitest, and a browser check on the local `PAN` project:

- **J3**: a "Rollout" column group with two leaves sharing the Resolved state; drag and drop and "Move to"; the
  `board:` history entry; mobile layout.
- **J4**: sprint created through the UI; backlog reorder; "Move to sprint"; capacity of 6 h/day with one team day off
  (9 days, 54 h); start; sprint board shows only the sprint's items; closing moved PAN-4 to Sprint 2 with history; a
  closed sprint refuses edits with a message.
- **J5**: a text query, opened in the builder, saved as "Meus bugs abertos na sprint atual", returns only PAN-7; bulk
  edit moved it to Sprint 3 with history; the Links tab shows "Bloqueado por".
- **J6**: Sprint 1 burndown in items (1 → 0 on its first day) on the Reports page; a "Sprint" dashboard built
  through the UI with that burndown, velocity and a bar chart of "Meus bugs abertos na sprint atual"; after PAN-7
  moved to Sprint 2 the chart showed it ("New": 1), the same as the REST answer; the roadmap draws PAN-1 from 01/12
  to 20/01 with today and the months. MCP not called in the browser (it needs an API key); REST and MCP give the
  same numbers in the integration tests.

Local data after J6: project `PAN` with items PAN-1..PAN-9; Sprint 1 closed (07–18/12), Sprint 2 active (21–31/12,
not started yet), Sprint 3 planned; PAN-7 in Sprint 2; PAN-1 dated 01/12–20/01; dashboard "Sprint".

## 2. Decisions

| ADR | Decides |
|---|---|
| [0001](adr/0001-field-engine-inside-projects.md) | The field engine lives inside Projects (not tars) until a second use appears |
| [0002](adr/0002-form-layout.md) | Item form layout |
| [0003](adr/0003-workflow-rules.md) | Workflow rules; a move reason is optional |
| [0004](adr/0004-boards-scope.md) | J3 = kanban only; card placement computed; lazy default boards; removed items hidden |
| [0005](adr/0005-planning-scope.md) | Rank format; sprints are iterations with dates; one sprint board per project on the requirement level; capacity = weekdays minus team and member days off; closing moves unfinished items |
| [0006](adr/0006-queries.md) | One query tree with parser and formatter on the backend; in-memory evaluation capped at 1000 rows; all-or-nothing bulk edit; OData deferred |
| [0007](adr/0007-reports-from-history.md) | J6: reports replay the item history (no snapshots); days in the caller's zone; done = `completed`; query trend narrowed; dashboards in one table; read-only roadmap |
| [0008](adr/0008-project-key-aliases.md) | The project key can change; old keys stay reserved aliases that keep resolving |

The [contracts](contracts/) folder holds the J2–J6 contracts handed to the build agents: every route, DTO, rule and MCP
tool of each step. The module docs in [docs/modules/projects](../../modules/projects/) describe the result.

## 3. How the work was run

Each step followed the same loop:

1. Write a contract (`contracts/jN-contract.md`): routes, DTOs, rules, migrations, MCP tools, tests.
2. Split it into independent parts (for example backend items / backend queries / frontend) and build each one in its
   own git worktree and branch (`jN-<part>`), then merge into `feat/projects-module` with `git merge --no-ff`.
3. Integrate and fix, then run every check from section 4.
4. Check the goal in the browser on local data.
5. Update the module docs (`docs/modules/projects/{en,pt-BR}`), `docs/architecture/{en,pt-BR}/mcp-server.md`, the
   README step table and, for important decisions, a new ADR.
6. Commit the step.

The merged `j2-*`..`j5-*` and `worktree-agent-*` branches and their worktrees under `.claude/` still exist; they can
be deleted.

## 4. How to run things

```powershell
# backend (stop the running API first: it locks the Host DLLs)
cd backend; dotnet build
dotnet test tests/Pottmayer.Pandora.Modules.Projects.Tests --no-build
dotnet test tests/Pottmayer.Pandora.IntegrationTests --no-build --filter "FullyQualifiedName~Projects|FullyQualifiedName~Mcp|FullyQualifiedName~Locali"

# migrations (local DB only)
cd migrations; migris apply local; migris rollback local; migris apply local

# frontend
cd client-web; npm run lint; npx tsc -b --noEmit; npx vitest run
```

- Dev servers come from `.claude/launch.json`: `pandora-backend` (port 61183) and `pandora-frontend` (port 5173).
- Calling the API from the browser console while logged in:
  `const {apiClient: c} = await import('/src/lib/api/client.ts')`, base path `/api/v1.0/projects`, unwrap the
  response with `r.data?.data ?? r.data`.
- Native HTML5 drag and drop cannot be driven by synthetic mouse events; dispatch `DragEvent`s from JS.
- `privacy.test.ts` (Finances) failed once in a full vitest run and passes alone; it is unrelated to Projects.

### Code map (backend `backend/src/Modules/Projects`)

- Boards: `Domain/Aggregates/Board.cs`, `Application/Services/BoardEditor.cs`, `Application/Commands/MoveCard/`.
- Planning: `Domain/ValueObjects/Rank.cs`, `Domain/Aggregates/Iteration.cs`, `Application/Services/IterationEditor.cs`,
  `Application/Services/ItemRanking.cs`.
- Items: `ItemEditor` / `ItemEditScope` (shared item validation), `TreeNodes` / `ITreeNode`.
- Queries: `Domain/Querying/*` (`QueryParser`, `QueryFormatter`, `QueryFields`, `QueryCompiler`, `QueryRow`,
  `QueryScope`) and `Application/Services/QueryRunner.cs`.
- Reports: `Domain/Reporting/ItemTimeline.cs` (replays an item's history per day), `Application/Services/Reports.cs`
  (pure math), `ReportRunner.cs` (loads timelines, runs each report), `DashboardRules.cs` (widget configs).
- Controllers: `BoardsController`, `IterationsController`, `QueriesController`, `ReportsController`,
  `DashboardsController` (plus J1/J2 ones).
- MCP: `BoardTools`, `PlanningTools`, `QueryTools`, `LinkTools`, `AreaReleaseTools`, `ReportTools`, `DashboardTools`
  (94 Projects tools, 335 in total).
- Frontend J6: `lib/reports.ts` (requests, series, grid, roadmap scale), `components/reports/*`, pages `ReportsPage`,
  `DashboardsPage`, `RoadmapPage`; the chart wrapper moved to `src/components/charts/` (shared with Finances).
- Host: `LocalizedHttpErrorMapper` fills format arguments from error metadata.
- Migrations: `migrations/migrations/projects/` (J3 `20261211120000`–`120004`, J4 `20261212120000`–`120003`, J5
  `20261213120000`–`120003` and `20261213120100`–`120101`, J6 `20261214120000`).

Patterns: tars CQRS (`CommandHandlerBase`, Ok/Fail), `IUnitOfWorkFactory.ExecuteAsync`, `ProjectAccess.RequireAsync`
for roles; validation errors → 422, conflicts → 409. The unit of work commits even when a handler fails, so handlers
validate before they mutate. `Result<T>` cannot hold null.

## 5. Working rules for this project

- Branch per project, one commit per step without asking; **no push, no PR, no merge** unless the user asks.
- Conventional commits whose body ends with a `Tests:` line; show the message after each commit; **never** a
  `Co-Authored-By` trailer.
- Stage paths by name (never `git add -A`); never stage `.claude/`, the modified
  `backend/src/Host/Pottmayer.Pandora.Host/appsettings.json` (local secrets) or `migrations/seed/seed.local.sql`.
- Never edit an applied migration; add a new one. Enum values in the DB use hyphens.
- Talk to the user in pt-BR; code, commits and English docs in English. LF line endings. Edit i18n JSON by inserting
  text, not by re-serialising the file.
- Decisions that are the user's: at least two options, ⭐ on the recommended one. In autonomous runs, decide and record
  an ADR when it matters.
- Say what was and was not verified.
- Tars candidates (move only when a second use outside Projects appears): fractional rank, the `ItemChanges` diff, the
  query tree, the field engine.

## 6. Known gaps and follow-ups

Scope deviations from the spec:

- The sprint board works on the requirement level, not task children per parent (spec §6.4; ADR 0005).
- OData is deferred to the OData project (ADR 0006).
- Members have no display names (members are not planned).

J6 deviations from its contract:

- Board style rules still evaluate dates in UTC (`QueryRunner.Today`); queries and reports use the caller's zone.
- `ChartCard` stays in Finances (tied to its saved views); only `Plot` and the palette moved to
  `src/components/charts/`.
- A query chart of kind `trend` returns its flow in `QueryChartDto.flow`; `LeadCycleDto.lead`/`cycle` are null with
  no items.
- `GET reports/burndown` also takes `current=true` (the active sprint; `Reports.NoCurrentSprint` without one).
- `projects_get_dashboard` runs each widget's report through the mediator (no extra seam interface).

Ranks and boards:

- No rank rebalancing (`ponytail:` comment in `Rank.cs`).
- MCP `projects_move_card` takes no after/before neighbours.
- Two simultaneous first reads of the board list on a pre-J3 project can return a 500 (lazy default board creation).
- Column mappings are not adjusted when a type moves level or gains states; such states show in `unmappedStates`.

Queries:

- Board style colors use `TimeProvider.System` and UTC.
- A `changed-since` / `was-ever` style rule does not see the move's own revision.
- A bulk edit that changes nothing still sets `UpdatedAt`.

Reports and dashboards:

- Creating two dashboards with the same name at the same instant returns a 500 instead of 409 (check, then insert;
  the same pattern as the other names in the module).
- A dashboard is replaced whole on save (no merge of concurrent edits).
- The roadmap is read only (no dragging bars).

UI nits:

- "Tirar do grupo" is enabled on top-level columns.
- The sprint header layout shifts after the sprint starts.

## 7. After the release

The module shipped on 2026-12-08 with J1–J6, the J7 Assistant tools (`contracts/j7-assistant-contract.md`) and the
screens redesign. The Agenda and Notes integrations were not built; they are listed with the other
[future ideas](../../modules/projects/en/implementation-status.md#future-ideas). If one is picked up, it starts with its contract
(`contracts/j7-<name>-contract.md`) and follows the loop in section 3, built one part after the other, without agents or
worktrees. Members, the other collaboration and productivity features, GitHub and CSV were dropped on 2026-12-07.
