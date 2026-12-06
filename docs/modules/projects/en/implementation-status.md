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

## Not yet

| Step | What |
|---|---|
| J2 | Editing the process: levels, types, allowed parents, states, transitions, custom fields |
| J3 | Boards with nested columns and lanes |
| J4 | Backlogs and rank, sprints, capacity |
| J5 | Queries (filter builder and text syntax), saved queries, bulk edit, links, OData |
| J6 | Reports, charts, dashboards, roadmap |
| J7 | Members: inviting people, assignees from the members |

The Links tab is a placeholder until J5; the assignee field exists but has no picker until J7.
