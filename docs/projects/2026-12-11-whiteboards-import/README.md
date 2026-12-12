# Whiteboards: diagrams from code and files (W6)

[Português](README.pt-BR.md)

**Status:** done (2026-12-11) on `feat/whiteboards-rebuild`.

Wave W6 of the [Miro parity plan](../2026-12-11-whiteboards-miro-parity/README.md): Mermaid code and draw.io files
become board items.

## Decisions (2026-12-11)

| # | Decision |
|---|---|
| D1 | The import runs **in the backend**: our own parsers in C#, positions from **MSAGL** (Microsoft Automatic Graph Layout, MIT). The web and MCP call the same code. |
| D2 | Mermaid: **flowchart, sequence, class and ER** diagrams. |
| D3 | **One-time import**: the code becomes ordinary items, edited by hand afterwards; importing again adds a new copy. |
| D4 | No "describe it" box: free text to diagram stays with agents over MCP. |
| D5 | draw.io: `.drawio`/`.xml` files (compressed pages too); every page comes in as a frame named after it, side by side. |

## What comes in

| Source | Becomes |
|---|---|
| Mermaid `flowchart`/`graph` (TD, TB, BT, LR, RL) | Shapes from the `flowchart` and `basic` packs by node shape (`[]` process, `()` rounded, `([])` terminator, `[[]]` predefined, `[()]` database, `(())` circle, `{}` decision, `{{}}` preparation, `[/ /]` data, `[\ \]`, `[/ \]` and `[\ /]` trapezoids, `>]` flag), connectors by link (`-->`, `---`, `-.->`, `==>`, `--o`, `--x`, `<-->`, labels `|text|` or `-- text -->`, chains and `&`), `subgraph` as frames, `style`/`classDef`/`:::` fill, stroke and text color, `%%` comments. |
| Mermaid `sequenceDiagram` | One `sequence` item: `participant`/`actor` (with `as` aliases), messages (`->>`, `-->>`, `->`, `-->`, `-x`, `-)`), `Note over/left of/right of`, `alt`/`else`, `opt`, `loop`, `par`/`and`. |
| Mermaid `classDiagram` | `uml.class` shapes (attributes and methods sections; `<<interface>>` and `<<enumeration>>` pick `uml.interface` and `uml.enum`), connectors for inheritance, realization, composition, aggregation, association and dependency with their arrows and labels. |
| Mermaid `erDiagram` | `dbtable` items (columns with type, `PK`, `FK`, `UK`, comment) and crow's-foot connectors from the cardinalities, with the relationship's label. |
| draw.io | Vertices as shapes (rectangle, rounded, ellipse, rhombus, cylinder, hexagon, triangle, parallelogram, cloud, and the flowchart styles; anything else a rectangle), text-only cells as text, swimlanes and containers as frames, edges as connectors (waypoints, labels, arrows, dashes), fill/stroke/font colors as `#rrggbb`. Labels lose their HTML formatting. Images and custom stencils are skipped and counted. |

Anything not understood is skipped and reported as a warning (line number for Mermaid); an import with nothing usable
fails with the first problem.

## API

- `POST /api/v1.0/whiteboards/import` `{ "format": "mermaid" | "drawio", "source": "…" }` → `{ items, warnings }`:
  items in the document format, placed from (0, 0), with their own ids. It changes no board. Source up to 500 KB;
  up to 500 nodes.
- MCP `whiteboards_import_diagram(boardId, format, source, x?, y?)`: the same, added to the board at `x`, `y`
  (default: right of what is there), as one undoable change like `whiteboards_add_items`.
- Web: "Import diagram" in the board menu opens a dialog (paste Mermaid, or pick a draw.io file); the items land at
  the middle of the view, selected, as one undo step.

## Steps

| # | Step |
|---|---|
| I1 | Contract; MSAGL added; a layout service (layered, a direction, node sizes in, positions and edge routes out). |
| I2 | Mermaid flowchart. |
| I3 | Mermaid sequence. |
| I4 | Mermaid class. |
| I5 | Mermaid ER. |
| I6 | draw.io. |
| I7 | The endpoint and the MCP tool. |
| I8 | The web dialog. |
| I9 | Tests, docs, browser check. |

## Outcome

All steps built. The backend lives in `Application/Importing/` (`MermaidImport` reads the header and splits the
statements; `MermaidFlowchart`, `MermaidSequence`, `MermaidClass`, `MermaidEr`, `DrawioImport`; `GraphLayout` over
MSAGL 1.1.6; `DiagramBuilder`; `DiagramImport` checks the result as a board document). draw.io files are read with DTDs
turned off. The web dialog inserts through `Engine.insert`, the paste path centered on the view.

- **Checked:** 18 unit tests (layout and one per format, bad sources, warnings), an integration test for the MCP tool
  and the endpoint, and in the browser a flowchart with a subgraph and an ER diagram imported through the dialog, the
  warning shown, and the undo button taking the whole import back.
- **Not checked in the browser:** sequence and class diagrams and a draw.io file (covered by the unit tests only).
- **Known:** warnings come in English; Ctrl+Z right after the dialog closes needs a click on the board first.
