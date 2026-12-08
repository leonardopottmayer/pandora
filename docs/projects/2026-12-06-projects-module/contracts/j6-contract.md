# Projects J6 — reports, dashboards, roadmap: shared contract

Repo G:\dev\pandora, branch feat/projects-module (J1–J5 built, head 659e5800). Spec:
docs/projects/2026-12-06-projects-module/spec.md §5.2, §8.7, §8.8, §11 J6 ("done when": the sprint's burndown and the
velocity of the last sprints show on a dashboard; a chart built from a saved query updates as items change). Read
CLAUDE.md, docs/architecture/en/coding-standards.md, docs/modules/projects/en, STATUS.md and ADRs 0001–0007 in the
project folder (**ADR 0007 decides how reports read the history**). Copy the J4–J5 patterns.

## Scope (decided)

- Reports: burndown, burnup, velocity, cumulative flow (by category), lead and cycle time, trend (opened vs closed per
  week), query charts (pie, bar, stacked bar, pivot, trend). All computed on read from items + `prj015_item_history`.
- Dashboards (personal or shared) with widgets on a 12-column grid.
- Roadmap: read-only timeline of portfolio items, dependencies and releases.
- `@today` (queries) and every report day use the caller's effective time zone.
- Not in J6: snapshot tables, per-column cumulative flow, historical query trend, forecasting, roadmap drag.

## The timeline engine (backend, `Domain/Reporting/`)

- `ItemTimeline.Build(item, revisions, types, iterationPaths, releaseNames)`: replays the revisions oldest first from
  the creation revision. Tracks `type`, `state`, `iteration`, `release`, `storyPoints`, `remainingWork`,
  `completedWork`, plus the created instant. A field never in the history takes the current value.
- `timeline.At(day, zone)` → `ItemDay(typeName, category, iterationPath, releaseName, storyPoints, remainingWork,
  completedWork, exists)`: the values after the last revision of that local day; `exists` is false before the item
  was created. Category: the state of that name in the type of that day (current project process), else `proposed`.
- `timeline.Transitions(zone)` → the days the item entered each category (for lead/cycle time and the trend).
- Pure, no I/O; unit tests cover: creation revision, a field never changed, a rename of the state's type, a state name
  no longer in the process, several revisions on one day, days before creation, a sprint move mid-sprint, a reopen.
- `ReportLoader` (Application): loads the project's items, revisions (`IItemRevisionRepository.ListForProjectAsync`),
  types, iterations, releases and the zone (`IEffectiveTimeZoneResolver.ResolveAsync(userId)`), and builds the
  timelines once per request.
- Limits: a date range ≤ 366 days (`Reports.RangeTooLong` 422); `from ≤ to` (`Reports.InvalidRange` 422).

## Metrics

`metric`: `points` (storyPoints, null = 0), `hours` (remainingWork for remaining/scope, completedWork is not used),
`count` (1 per item). Default `points`. Unknown → `Reports.InvalidMetric` 422. Items in `removed` are left out on the
days they are removed. Done = `completed`.

## Routes (`ReportsController`, `api/v{version}/projects/{key}`, read = projects.read, reader)

| Route | Answer |
|---|---|
| `GET reports/burndown?iterationId=&releaseId=&metric=` (exactly one of iteration/release) | `BurndownDto(metric, from, to, days: BurndownDayDto[] {day, remaining, completed, scope, ideal})` |
| `GET reports/velocity?count=6&metric=` (count 1–20) | `VelocityDto(metric, sprints: VelocitySprintDto[] {iterationId, name, startDate, endDate, committed, completed}, average)` |
| `GET reports/cumulative-flow?from=&to=&levelId=&savedQueryId=` | `FlowDto(from, to, days: FlowDayDto[] {day, proposed, inProgress, resolved, completed})` |
| `GET reports/lead-cycle?from=&to=&levelId=&savedQueryId=` | `LeadCycleDto(items: LeadCycleItemDto[] {id, key, title, completedOn, leadDays, cycleDays?}, lead: PercentilesDto {p50, p85, p95, average}, cycle: PercentilesDto?)` |
| `GET reports/trend?from=&to=&savedQueryId=&text=` | `TrendDto(weeks: TrendWeekDto[] {weekStart, opened, closed, open})` |
| `POST reports/query-chart { savedQueryId? , query? , text?, chart, groupBy, splitBy?, aggregate, from?, to? }` | `QueryChartDto(chart, groupBy, splitBy, aggregate, series: QueryChartPointDto[] {group, split?, value}, total)` or, for `chart = "trend"`, `FlowDto` |
| `GET roadmap?levelId=&from=&to=` | `RoadmapDto(items: RoadmapItemDto[] {id, key, title, itemTypeId, stateId, category, startDate?, endDate?, releaseId?, parentId?}, dependencies: {fromItemId, toItemId}[], releases: {id, name, targetDate?, state}[])` |

Rules:

- **Burndown** (sprint): days from the sprint's start to its end. On each day, scope = metric over the items in the
  sprint (iteration path equal to the sprint's path that day) and not removed; completed = the part of scope in
  `completed`; remaining = scope − completed. Ideal: scope of the first day falling linearly to 0 on the last working
  day, flat on non-working days (weekends and the sprint's team days off). Days after today are returned with nulls
  for remaining/completed/scope and the ideal filled. A sprint without dates → `Reports.NotASprint` 422.
- **Burndown** (release): days from the first item's entry into the release to the release's target date (or today
  when later or missing), the same series; the ideal goes from the first day's scope to 0 on the target date (no
  target → no ideal, nulls).
- **Burnup** is the same DTO (the screen draws completed and scope).
- **Velocity**: the last `count` closed sprints by end date. committed = scope on the first day; completed = the
  completed part on the last day. average over the returned sprints.
- **Cumulative flow**: items of the level (default: every level), or the items a saved query matches today; per day
  the count in each category (removed left out).
- **Lead and cycle time**: items whose last entry into `completed` falls in `[from, to]` (default the last 90 days),
  narrowed by level or saved query. lead = completed day − created day; cycle = completed day − first day in
  `in-progress` (or `resolved` when it was skipped), null when it never was. Percentiles by nearest rank. Rows capped
  at 1000 (newest first).
- **Trend** (spec "bugs trend"): items matching the saved query or text filter (default `type = Bug`); per ISO week
  (Monday, caller's zone): opened = created that week, closed = first entry into `completed` that week, open = not
  completed at the end of the week.
- **Query chart**: exactly one of `savedQueryId`, `query`, `text`. `chart`: `pie`, `bar`, `stacked-bar`, `pivot`,
  `trend`. `groupBy` / `splitBy`: any query field that groups (type, state, category, assignee, priority, tags (one
  point per tag), iteration, area, release, a select custom field); `splitBy` only for `stacked-bar` and `pivot`.
  `aggregate`: `count` or `sum:<numeric field>`. Empty groups show as `null`. `trend` ignores groupBy/aggregate and
  answers the cumulative flow of the matching items over `[from, to]` (default the last 30 days) — ADR 0007.
  Errors: `Reports.InvalidChart`, `Reports.InvalidGroupBy`, `Reports.InvalidAggregate` (422); query errors as J5.
- **Roadmap**: items of the level (default: the first `portfolio` level; none → the top level), not removed;
  `endDate` = targetDate ?? dueDate; items without any date are returned with nulls (the screen lists them apart);
  `from`/`to` narrow to bars that overlap. Dependencies: `predecessor` links between returned items. Releases: all
  not archived.

## Dashboards

Migration `20261214120000-create-table-prj025-dashboard` (ALTER-only rule as before):
`prj025_dashboard`: id, project_id (FK cascade), owner_id uuid, name VARCHAR(100), is_shared BOOL DEFAULT false,
widgets JSONB NOT NULL DEFAULT '[]', created_at, updated_at; unique (project_id, owner_id, lower(name)).

Widget (camelCase JSON): `{ id: uuid, kind, title?: string (≤ 100), x: 0–11, y: ≥ 0, w: 1–12, h: 1–8, config }`, x + w
≤ 12, ≤ 30 widgets. `kind` and `config`:

| kind | config |
|---|---|
| `burndown`, `burnup` | `{ iterationId? \| releaseId? \| current: true, metric }` (`current`: `@current-sprint`) |
| `velocity` | `{ count, metric }` |
| `cumulative-flow` | `{ days: 7–366, levelId?, savedQueryId? }` (window ending today) |
| `lead-cycle` | `{ days, levelId?, savedQueryId? }` |
| `trend` | `{ weeks: 1–52, savedQueryId? }` |
| `query-chart` | `{ savedQueryId, chart, groupBy, splitBy?, aggregate, days? }` |
| `query-count` | `{ savedQueryId }` (one number) |
| `query-list` | `{ savedQueryId, limit: 1–50 }` |

Validation on save: shapes, ranges, overlap allowed (the screen avoids it), referenced iteration/release/level/saved
query exist in the project (`Dashboards.InvalidWidget` 422 naming the widget). A widget whose saved query was deleted
later renders an "unavailable" state; it does not fail the dashboard. A personal saved query of someone else cannot
be used on a shared dashboard (`Dashboards.InvalidWidget`).

Routes (`DashboardsController`): `GET {key}/dashboards` (mine + shared) → `DashboardSummaryDto(id, name, isShared,
ownerId, isMine, widgetCount)`; `GET {key}/dashboards/{id}` → `DashboardDto(id, name, isShared, ownerId, isMine,
widgets)`; `POST {key}/dashboards { name, isShared, widgets? }`; `PUT {key}/dashboards/{id} { name, isShared,
widgets }` (owner only, Forbidden); `DELETE` (owner or project admin). `POST {key}/dashboards/{id}/duplicate` → a
personal copy. Errors: `Dashboards.NotFound`, `Dashboards.InvalidName`, `Dashboards.NameTaken` (409),
`Dashboards.InvalidWidget`. Read and write follow the saved queries' permissions and project roles.

Widgets fetch their data from the report routes above (one request per widget); there is no "render dashboard"
endpoint. MCP gets one (below) so an agent can read a dashboard as numbers in one call.

## `@today` in the caller's zone

`QueryRunner.LoadScopeAsync` callers pass `today` from `IEffectiveTimeZoneResolver` instead of UTC. Board style colors
keep `TimeProvider.System` but take the zone the same way. Update STATUS §6 (gap closed) and the queries doc.

## MCP tools (new `ReportTools`, `DashboardTools` under Presentation/Mcp)

`projects_get_burndown`, `projects_get_velocity`, `projects_get_cumulative_flow`, `projects_get_lead_cycle_time`,
`projects_get_trend`, `projects_run_query_chart`, `projects_get_roadmap`; `projects_list_dashboards`,
`projects_get_dashboard` (the dashboard plus each widget's report numbers, an `error` per widget that cannot run),
`projects_create_dashboard`, `projects_update_dashboard`, `projects_delete_dashboard`. Same permissions and project
roles; integration tests like `QueryTools`. Fix the J5 gap too: the `QueryTools` hint lists area, release and
`linked:<kind>`.

## Frontend (client-web/src/modules/projects)

- **Shared charts first:** move `modules/finances/components/charts/Plot.tsx` and the card that loads it on demand
  (`ChartCard`) to `src/components/charts/` and update the Finances imports; nothing else in Finances changes.
  Add the plot types J6 needs (`DualAxes` is not needed; stacked bars come from `Column` with `stack`).
- Project views switch gains **Relatórios** (`projects/:key/reports`, `?report=burndown&...` in the URL) and
  **Dashboards** (`projects/:key/dashboards`, `projects/:key/dashboards/:id`) and **Roadmap**
  (`projects/:key/roadmap`).
- **Reports page**: report picker; parameters by report (sprint/release select, metric, range, level, saved query,
  chart kind, group/split, aggregate); the chart (burndown: remaining + ideal lines; burnup: completed + scope lines;
  velocity: committed vs completed columns with the average line; flow: stacked area by category; lead/cycle:
  scatter of items by completion day with p50/p85 lines plus the table; trend: opened/closed columns + open line;
  query chart: pie/bar/stacked bar, pivot as a table); "Adicionar a um dashboard" (pick a dashboard or create one)
  turns the current parameters into a widget; CSV of the numbers (client side).
- **Dashboards page**: list (Meus / Compartilhados) with New, Duplicate, Delete; a dashboard: CSS grid of 12 columns,
  each widget a card with its chart; **Edit mode** (toggle): add widget (kind + config form, the same parameter forms
  as the Reports page), edit, remove, move (← → ↑ ↓) and resize (w/h steppers); Save/Cancel; refresh button; widgets
  refetch when items change (invalidate report query keys on item, board, bulk and sprint mutations).
- **Roadmap page**: level select; a horizontal timeline (months header, today line, release markers as vertical
  lines with names), one bar per item from start to end (an item with one date shows as a point), coloured by
  category; dependency arrows between bars (SVG overlay); items without dates listed under the chart ("Sem datas");
  zoom (month/quarter); a bar opens the item drawer. Plain CSS/SVG, no timeline library.
- Dates follow the user's preferences; empty states for no sprints / no closed sprints / no data.
- i18n en + pt-BR (insert text, do not re-serialise the JSON). Vitest for pure helpers (ideal-line display, widget
  grid placement and moves, roadmap scale and bar geometry, report URL params) and component tests for the widget
  editor and the dashboard grid.

## Parts (one worktree and branch each, merged with `--no-ff`)

1. `j6-engine` — timeline engine, ReportLoader, report routes, `@today` zone change, ReportTools + tests.
2. `j6-dashboards` — migration, dashboard aggregate/routes, roadmap route, DashboardTools + tests. Builds on the
   report DTOs of part 1 only through the routes' contracts above; `projects_get_dashboard` calls the report services
   after the merge (wire it in the integration step if part 1 is not merged yet).
3. `j6-frontend` — everything under Frontend, against the DTOs above.

## Done when

On the local `PAN` project: a dashboard "Sprint" holds the burndown of Sprint 2 (or the current sprint) and the
velocity of the last sprints, both with data replayed from the J4–J5 history; a query chart widget built from "Meus
bugs abertos na sprint atual" changes after an item in it is moved; an agent reads the same dashboard through
`projects_get_dashboard` with the same numbers.

## Rules for every agent

- Touch only the files you own; say in your report if you had to touch another.
- Never edit existing migrations; never print or commit secrets from appsettings; don't stage appsettings.json or
  .claude/.
- Code, comments and docs in English; user-facing pt-BR only in resx / i18n.
- Build and run your tests before finishing (integration tests use Testcontainers/Docker).
- Commit on your branch with a conventional commit whose body ends with a `Tests:` line, NO Co-Authored-By
  trailer. Do not push. Report branch, commit hash, decisions, anything not done.
