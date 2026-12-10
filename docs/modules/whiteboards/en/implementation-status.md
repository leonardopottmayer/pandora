[← Whiteboards](../README.md) · [Português](../pt-BR/implementation-status.md)

# Implementation status

Built in the [Whiteboards project](../../../projects/2026-12-06-whiteboards/README.md) (Q) and
[Whiteboards 2](../../../projects/2026-12-09-whiteboards-2/README.md) (W), one step at a time, each with its contract,
its MCP tools and the fluidity budget measured on a 5,000-item board.

## Built

| Step | What |
|---|---|
| Q1 | The module (boards, document, version), the engine base (host interface, registries, viewport, renderer, spatial index), basic shapes and sticky notes, selection, move, resize, rotate, undo, autosave, 10 MCP tools |
| Q2 | Rich text in every item that holds text, the TipTap editor overlay |
| Q3 | Connectors: attached or free ends, straight, curved and elbow routing, arrowheads, rich-text labels |
| Q4 | Frames, groups, arranging (order, align, distribute), the system clipboard, shortcuts, `_align_items` |
| Q5 | Images (upload, preview, cache), the pen and eraser, the minimap |
| Q6 | Export PNG / SVG / PDF, present mode, templates (built-in and the user's), the board's picture for the list and for agents |
| Q7 | Shape libraries (flowchart, org chart, mind map, BPMN, UML, ER), sections, swimlanes, the UML and crow's foot connector ends, a template per library |
| Q11 | These docs |
| W1 | Free text, 16 more basic shapes, lock, fill opacity, vertical alignment, fonts, copy and paste style, sticky text that fits and sticky sizes, sizes while resizing, frame presets, board background and initial view, swapping a connector's ends, `_update_board_settings` ([Whiteboards 2](../../../projects/2026-12-09-whiteboards-2/README.md)) |
| W2 | Quick add from an item's anchors, bending a connector by hand (`waypoints`), line jumps (`board.lineJumps`) |
| W3 | Mind maps and trees: `treeParent`, `treeLayout`, `collapsed`, Tab and Enter, automatic layouts (right, both, down), branch colors, collapse with a count, reparenting by drag, subtree delete and copy, MCP tree nodes |
| W4 | Icons and logos (`icon`: Lucide and a curated Simple Icons set, loaded on use, searched with the shapes, brand color), data flow (Yourdon and Gane-Sarson), value stream and AI-agent libraries, 7 templates (Venn, fishbone, T-chart, decision tree, concept map, data flow, cloud architecture), MCP icons with close-name hints |
| W5 | Big boards: find (Ctrl+F), the board as a list, links (URL or item, `?item=`, Back), layers that hide and lock (`board.layers`, `layer`), board file export and import (`.board.json` with images), MCP `link`, `layer` and `layers` |
| W6 | Structured items: code blocks colored by highlight.js (22 languages, line numbers, board or dark theme), grids of rich-text cells (header, column widths, cell fills, Tab and Enter between cells), flip cards with a saved side; MCP fields on add and update |
| W8 | Version history: checkpoints kept by the database on saves (every 10 minutes of editing, before an agent's change, before a restore), named versions, the 100 newest unnamed kept, a read-only preview on the canvas, restore; MCP `_list_versions`, `_restore_version` and `_get_board` with `historyVersion` |
| W9 | These docs brought up to date |

Tests: backend unit tests (`Pottmayer.Pandora.Modules.Whiteboards.Tests`), integration tests
(`IntegrationTests/Modules/Whiteboards`, plus the MCP coverage test) and the engine's Vitest tests next to its files.

## Not built

- **Diagrams from code** (Q8, Q9): postponed on 2026-12-09, no Mermaid in Pandora for now.
- **Live Pandora items on a board** (W7: a Notes page, an Agenda task, a Projects item): skipped on 2026-12-09.
- **OData sets** (Q10): moved to the [OData project](../../../projects/2026-12-06-odata/README.md), step O7.
- **Left out on purpose:** real-time collaboration, comments, voting, touch-first drawing, plugin loading,
  deleting image bytes.

## Future ideas

What the Whiteboards 2 [backlog](../../../projects/2026-12-09-whiteboards-2/backlog.md) left out, for when there
is a need: smart drawing (strokes that become shapes), a highlighter and a lasso; diagrams from code; collaboration
and what comes with it (comments, presence, voting, item authors); and spinning the board off as a product of its own.
