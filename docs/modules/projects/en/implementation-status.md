[← Projects](../README.md) · [Português](../pt-BR/implementation-status.md)

# Implementation status

## Built — J1 (2026-12-06)

- Projects: create from a template (basic, agile, scrum), rename, archive, delete; the creator is admin.
- Items: numbering per project, the tree by allowed parents, every system field, rich text, optimistic
  concurrency, delete refused while there are children.
- Comments, attachments (shared file store, 25 MB) and the history of every change.
- 18 MCP tools; the coverage test includes the module.
- Screens: the project list, the item tree with search and type filter, the item drawer with its tabs.
- Tests: domain unit tests (`Pottmayer.Pandora.Modules.Projects.Tests`), integration tests
  (`IntegrationTests/Modules/Projects`, plus an MCP test) and a frontend test of the tree.

## Built — J2 (2026-12-06)

- The process editor (`/projects/:key/settings/process`, admin only): item types (level, parents, color, icon,
  description template, hidden system fields, enabled), their states, transitions with reasons and custom fields;
  portfolio levels; the project's custom fields.
- Workflows on items: only allowed moves, the transition's reasons, the reason in the item and its history.
- Custom fields of eleven types on the item form and in its history.
- 18 more MCP tools (36 in the module).
- Tests: unit tests of the workflow and field rules, integration tests of the process, the fields and their MCP
  tools, and the "Spike" type of the step's goal.

## Built — J3 (2026-12-07)

- Kanban boards: one per backlog level, created automatically (with the project, with a level, or on first read
  for older projects), plus extra boards on any level.
- Columns as a tree of any depth (groups and leaves), each leaf mapping one state per item type; WIP limits shown,
  definition of done, color; manual lanes with a default one; the fields a card shows.
- Moving a card by drag and drop or the "Move to" menu: through the workflow when the state changes, recorded in
  the history when only the column changes (leaves sharing a state).
- 15 more MCP tools (51 in the module).
- Tests: unit tests of the column tree and card placement, integration tests of the boards, the "Rollout" goal
  (two leaves sharing *Resolved*), lanes, roles and the MCP tools; frontend tests of the board helpers and view.

## Built — J4 (2026-12-07)

- Rank: every item has a fractional rank; backlogs and board columns follow it; dragging changes one row.
- Backlogs per level (`/projects/:key/backlog/:levelId`): rank order, completed hidden by default, quick create,
  "Move to sprint".
- Iterations as a tree (Process › Iterations); an iteration with dates is a sprint, planned → active → closed.
- Sprints (`/projects/:key/sprints/:iterationId`): the sprint's backlog with planned work against capacity, its board
  (the project's sprint board filtered to the sprint) and capacity (hours per day, member and team days off).
  Closing moves the unfinished items to another sprint or the backlog, with history.
- 11 more MCP tools (62 in the module); item and board tools take `iterationId`.
- Tests: unit tests of the rank and the capacity math; integration tests of rank, the iteration tree and the
  sprint goal (plan against capacity, run on the board, close moving what was left), plus the MCP tools; frontend
  tests of the planning helpers, backlog reorder, the close dialog and in-column reorder.

## Built — J5 (2026-12-07)

- Queries (`/projects/:key/queries`): a filter builder and a text syntax editing the same query tree (parsed and
  formatted by the backend), columns, sort, group by with counts and sums, flat or tree, CSV export; saved
  queries, personal or shared. Run through REST and MCP with the same rules (in memory, up to 1000 rows).
- Bulk edit from query results and the backlog: all or nothing, one history entry per changed item.
- Links between items (related, blocks, duplicates, predecessor) and the Links tab; areas (tree) and releases on
  items; board filters and style rules as query trees.
- 20 more MCP tools (82 in the module then).
- Tests: unit tests of the parser, formatter and evaluator; integration tests of queries (the "my open bugs in the
  current sprint" goal through REST and MCP), saved queries, board filters and styles, areas, releases, links and
  bulk edit; frontend tests of the query and bulk helpers, the filter builder and the bulk edit drawer.

## Built — J6 (2026-12-07)

- Reports replayed from the item history in the caller's zone (no snapshots): burndown and burnup of a sprint or a
  release, velocity, cumulative flow, lead and cycle time, bug trend; charts of a saved query (pie, bars, stacked
  bars, pivot, trend). `@today` and `@current-sprint` in queries now use the caller's zone too (board style rules
  still use UTC).
- Dashboards (`prj025_dashboard`): personal or shared, up to 30 widgets on a 12-column grid, duplicate; a shared
  dashboard uses only shared saved queries.
- Roadmap: a level's items on a timeline with releases, today and dependencies.
- 12 more MCP tools (94 in the module); `projects_get_dashboard` returns every widget's numbers.
- Tests: unit tests of the timeline replay and each report, dashboard rules; integration tests of every report
  through REST and MCP (same numbers), the goal dashboard (burndown + velocity, a query chart that changes when an
  item moves), sharing, duplicate, roadmap; frontend tests of the report helpers, the widget editor and the grid.

## Built — J7, Assistant (2026-12-07)

- Four Assistant tools ([contract](../../../projects/2026-12-06-projects-module/contracts/j7-assistant-contract.md)):
  `create_work_item`, `list_work_items` (open, in a running sprint, or done), `update_work_item` (state by name or
  by todo/doing/resolved/done/removed, title, priority) and `comment_work_item`. Projects is an assistant area not
  shared with the model: names are resolved locally and results go only to the user.
- Tests: an integration test runs every tool (default project and type, names, keys, a pinned target, refusals);
  checked with the real model in the local Assistant ("cria um bug no PAN: …", "fecha o PAN-10", "comenta no 1: …").

## Built — screens redesign (2026-12-08)

- The project's sections in the app's sidebar under Projects, grouped like Finances (Overview; Work; Planning;
  Analysis; Setup), with a shared project picker in each screen's heading, replacing the row of view tabs and the Process button.
- New Overview screen; Items joins the tree and the backlog as Tree / By priority; an item opens on its own page
  (content left, grouped fields right, hours behind "Show hours") instead of a drawer.
- Board: WIP as "2 of max. 3" and the definition of done in the open; Sprints gains New sprint, Manage sprints and
  the Work queue tab; Releases gets its own screen; Settings is a hub of cards with a separate archive/delete box.
- Names in plain words: Saved searches, Timeline, Hierarchy (pt-BR: Buscas salvas, Painéis, Linha do tempo, Versões, Hierarquia).
- No API change. Frontend tests updated (board WIP text); checked in the browser.

## Future ideas

The module shipped as it is above. None of these is planned yet; each one starts with its own spec if picked up.

- **Agenda:** show dated items (sprints, target dates) in the Agenda calendar (the rest of J7).
- **Notes:** link items to Notes pages (the rest of J7).
- **Ctrl K search:** list the project sections (Board, Sprints, …) in the app search.
- **Assignee picker:** the assignee field exists but has no picker, because members were dropped from the plan.
- **OData:** the module's sets come with the OData project
  ([ADR 0004](../../../projects/2026-12-06-projects-module/adr/0004-boards-scope.md),
  [ADR 0005](../../../projects/2026-12-06-projects-module/adr/0005-planning-scope.md)).
