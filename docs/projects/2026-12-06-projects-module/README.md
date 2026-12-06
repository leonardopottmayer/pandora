# Projects module

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** planned. Started 2026-12-06.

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

## Steps

| Step | What | State |
|---|---|---|
| J1 | Projects, numbering, membership, templates, items, hierarchy, comments, attachments, history | planned |
| J2 | Workflows and the process editor | planned |
| J3 | The board engine, kanban boards | planned |
| J4 | Backlogs, sprints, capacity, the sprint board | planned |
| J5 | Queries (filter builder, text syntax), bulk edit, links, OData | planned |
| J6 | Reports, query charts, dashboards, roadmap | planned |
| J7+ | Members and later features | planned |

## Outcome

Filled when done.
