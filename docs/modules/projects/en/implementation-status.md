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

## Not yet

| Step | What |
|---|---|
| J5 | Queries (filter builder and text syntax), saved queries, bulk edit, links, OData |
| J6 | Reports, charts, dashboards, roadmap |
| J7 | Members: inviting people, assignees from the members |

Board style rules and filters, areas and releases come with J5
([ADR 0004](../../../projects/2026-12-06-projects-module/adr/0004-boards-scope.md),
[ADR 0005](../../../projects/2026-12-06-projects-module/adr/0005-planning-scope.md)). The Links tab is a placeholder until J5; the assignee field exists but has no picker until J7.
