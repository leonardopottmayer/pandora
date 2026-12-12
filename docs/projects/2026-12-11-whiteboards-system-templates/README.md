# Whiteboards: system templates

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** built (2026-12-11) on `feat/whiteboards-rebuild`.

The system packs ship a ready board for each diagram type the Miro survey (2026-12-09) found that the rebuilt Whiteboards can already draw. They show in the new-board gallery under "From the system", each
in the pack whose shapes it uses.

## Decision (2026-12-11)

| # | Decision | Chosen |
|---|---|---|
| D1 | Templates now, or the missing features first | **Templates now** for the types already drawable; the gaps stay separate work. |

## Templates

| Pack | Templates |
|---|---|
| `flowchart` | Flowchart, Algorithm flowchart, Decision tree, Cross-functional flowchart (swimlanes) |
| `bpmn` | BPMN order process |
| `mindmap` | Mind map, Concept map |
| `org` | Org chart |
| `uml` | Class diagram, Use case diagram, State machine |
| `dfd` | Data flow diagram |
| `vsm` | Value stream map |
| `er` | Database model (from [database tables](../2026-12-11-whiteboards-db-tables/README.md)) |
| `basic` | Work breakdown structure, Software architecture, Network diagram, T-chart, Gantt chart (a table), Logic model, Venn diagram, Fishbone diagram |

Every template is checked as a board by the pack test. Gallery previews lay trees out as the board does.

## Left

- **Not drawable yet:** charts (bar, pie, line), diagrams from Mermaid's code, UML sequence diagrams (lifelines).
- **Partial:** cloud architecture without provider service icons (AWS, Azure, GCP), no Cisco pack, Gantt only as a
  table, the fishbone drawn by hand with connectors.
