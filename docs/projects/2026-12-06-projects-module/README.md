# Projects module

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** in progress. Started 2026-12-06; J1 to J6 built on `feat/projects-module`.

## Goal

A work tracker in the spirit of Azure Boards and Jira inside Pandora: projects, custom item types and
workflows, backlogs, sprints and boards with nested columns. Built first among the new modules, so the
rest of the plan can be tracked in it.

## Decisions

- The [spec](spec.md) is the module's product plan of 2026-11-07, moved here from `docs/modules/projects`;
  the module's stable docs are written when it is built.
- Name kept as **Projects** ("Projetos"), over `Work` and `Boards`.
- Steps renamed from P1–P7 to **J1–J7**, so they do not clash with the MCP track's P1–P6.
- Everything customizable: item types and their hierarchy, states, custom fields, and board columns
  nested with no limit on depth or width.
- **Everything through MCP**: every step ships its tools; a step is not done until an agent can do what
  the screen does.
- Items have Discussion, Attachments, Links and History tabs from J1.
- One query engine for the screen, the API, MCP and OData, with a text syntax in J5; reports and
  query charts in J6.
- **J1 creates only the tables it uses** (`prj001`–`prj005`, `prj012`, `prj014`, `prj015`, `prj023`,
  `prj024`); the rest of the spec's tables come with their steps, as new migrations.
- **Attachments use the shared file store**: `prj024_file_blob` has the same shape as the other modules'
  blob tables (`MapFileBlobs`), not the spec's `(attachment_id, content)`.
- **Item edits are a `PUT` with every field and the version** it was loaded with, not the spec's
  `PATCH`; the MCP tool `projects_update_item` merges the arguments it gets into the current item.
- **The member role gets `projects.*`** through a migration in `admin`, like Goals.
- **Rich text for agents is plain text**: MCP tools take and return text (`#`, `-`, `1.`), turned into
  Notes blocks.
- **J2 was built in parallel** by three agents (workflow backend, custom fields backend, frontend) against a
  shared contract commit (5c6a4d75), merged into the branch.
- J2 decision records: [0001 — field engine inside Projects](adr/0001-field-engine-inside-projects.md),
  [0002 — form layout](adr/0002-form-layout.md), [0003 — workflow rules](adr/0003-workflow-rules.md).
- **J3 was built by two agents** (backend, frontend) against a markdown contract; decision record
  [0004 — what the boards leave for later](adr/0004-boards-scope.md).
- **J4 was built the same way**; decision record [0005 — rank, sprints and what J4 leaves out](adr/0005-planning-scope.md).
- **J5** by three agents (items, queries, frontend); decision record [0006 — queries](adr/0006-queries.md). OData waits for the OData project.
- **Development status and handoff** (where the work stopped, how to resume, known gaps): [STATUS.md](STATUS.md). Step contracts: [contracts/](contracts/).
- **J6** built in this session, step by step (no agents); decision record [0007 — reports from the history](adr/0007-reports-from-history.md).
- **Key rename** after J6: the project key can change, old keys stay aliases; [0008 — key aliases](adr/0008-project-key-aliases.md).

## Steps

| Step | What | State |
|---|---|---|
| J1 | Projects, numbering, membership, templates, items, hierarchy, comments, attachments, history | built (43effbee) |
| J2 | Workflows and the process editor | built |
| J3 | The board engine, kanban boards | built |
| J4 | Backlogs, sprints, capacity, the sprint board | built |
| J5 | Queries (filter builder, text syntax), bulk edit, links, OData | built |
| J6 | Reports, query charts, dashboards, roadmap | built |
| J7 | Integrations: Assistant built; Agenda and Notes moved to [future ideas](../../modules/projects/en/implementation-status.md#future-ideas) (the rest of §9 dropped) | built (Assistant) |

## Outcome

Filled when done.
