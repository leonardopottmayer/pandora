[← Whiteboards](../README.md) · [Português](../pt-BR/implementation-status.md)

# Implementation status

The module was first built in [Whiteboards](../../../projects/2026-12-06-whiteboards/README.md) (Q1–Q7) and
Whiteboards 2 (W1–W9), then rebuilt from scratch on `feat/whiteboards-rebuild` (2026-12-11) with a cleaner document
(type fields in `data`), packs instead of hard-coded shape libraries, and the engine split into pieces.

## Built

| Piece | What |
|---|---|
| Backend | Database (`wbd001`–`wbd011`); domain and persistence; the document format (`IBoardItemType` per type); system packs synced at startup; board commands and endpoints; history and picture; templates and images; packs API; 29 MCP tools; the picture cut to a frame; database tables and references; pack templates. |
| Web 1–2 | Board list, new board, the minimal editor (canvas, select, move, resize, rotate, undo, autosave, picture). |
| Web 3–5 | Rich text (TipTap), shapes from the packs, connectors. |
| Web 6–8 | Frames, groups, layer order, clipboard; the style bar, history panel and template gallery; find, present mode, minimap, export (PNG, SVG, PDF) and shortcuts. |
| Web 9–12 | Pen, icons and images; code blocks and flip cards; tables and swimlanes; trees and mind maps. |
| Database models | [Database tables](../../../projects/2026-12-11-whiteboards-db-tables/README.md) (T1–T5): the `dbtable` item, references drawn column to column, the side panel, the dialect, the `er` pack's "Database model" template. |
| Sequence diagrams | [Sequence diagrams](../../../projects/2026-12-11-whiteboards-sequence-diagrams/README.md): the `sequence` item with activation bars, fragments and notes, its side panel, the `uml` pack's "Sequence diagram" template. |
| Charts | [Charts](../../../projects/2026-12-11-whiteboards-charts/README.md): the `chart` item (column, bar, line, area, pie, donut), its data panel with paste from a spreadsheet, the `basic` pack's "Charts" template. |
| Canvas basics | [Canvas basics](../../../projects/2026-12-11-whiteboards-canvas-basics/README.md): quick add, snapping with guides, copy and paste style, line jumps, background and start view, links between items, pen modes (highlighter, eraser, lasso). |
| Packs (W3) | [Packs](../../../projects/2026-12-11-whiteboards-packs/README.md): 47 shapes added to flowchart, BPMN and UML; a `wireframe` pack (25 controls, 2 screens); cloud icon packs `aws`, `azure`, `gcp`, `kubernetes` (1,487 icons, a Cloud tab in the icons panel, one architecture template each). |
| Records (W4) | [Records](../../../projects/2026-12-11-whiteboards-records/README.md): the `records` item with table, kanban, timeline and 2×2 matrix views, drags on the board, a side panel with paste from a spreadsheet; task tracker and roadmap templates in `agile`, a priority matrix in `strategy`. |
| Formats (W5) | [Formats](../../../projects/2026-12-11-whiteboards-formats/README.md): layers, Twemoji stickers, the `doc`, `slide`, `journey` and `storymap` items with their side panels and drags; speaker notes in present mode; a `presentations` pack (5 decks); the journey and story map templates moved to the new items. |
| Import (W6) | [Import](../../../projects/2026-12-11-whiteboards-import/README.md): Mermaid flowchart, sequence, class and ER diagrams and draw.io files become board items, laid out with MSAGL; a dialog in the board menu, an endpoint and the `whiteboards_import_diagram` MCP tool. |
| Organization | [Organization](../../../projects/2026-12-12-whiteboards-organization/README.md): folders with subfolders as rows of the list page (path on top, drag, Move to…, search in every folder); gallery categories; thumbnails drawn on demand; the toolbar in groups (13 buttons). |
| Workshop templates | [Workshop templates](../../../projects/2026-12-11-whiteboards-workshop-templates/README.md): 60 templates in five new packs (meetings and retrospectives, ideation, research and design, agile, strategy); search and a pack filter in the new-board gallery. |
| System templates | [System templates](../../../projects/2026-12-11-whiteboards-system-templates/README.md): 24 ready boards in the system packs, one per diagram type the board can draw. |

## Left

- **Board settings for agents:** no MCP tool sets `board.background`, `view` or `lineJumps` yet.
- **An align tool for agents:** agents align by setting `x`/`y` with `whiteboards_update_items`.
- **Pack grants:** the tables are there; the admin screens wait for a pack that is not free. User packs have no upload
  yet.
- **Trees:** a branch line is drawn with its child node, so it is missing while only the parent is in view; there is
  no toolbar tool for a mind map (Tab on a sticky, shape or text starts one).
- **Import:** a one-time copy (no live link back to the code); Mermaid's other diagram types (state, gantt, mindmap…), draw.io images and custom stencils are not imported; import warnings are in English.
