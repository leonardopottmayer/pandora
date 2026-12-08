# Whiteboards: spec

[Summary](README.md) · [Português](spec.pt-BR.md)

## 1. Goal

A whiteboard of our own, as complete as the ones the user pays for today: an infinite board with
shapes, sticky notes, rich text, connectors, frames, images and pen, exported to PNG, SVG and PDF,
editable by agents through MCP, and generated from code in Mermaid's flowchart syntax.

Built from scratch: our own engine on Canvas 2D, no whiteboard library. The experience may take
inspiration from existing whiteboards; the look is Pandora's ([DESIGN.md](../../../client-web/DESIGN.md)).

## 2. Scope

In: everything in §7's steps.

Out, until there is a need:

- Real-time collaboration and sharing (one user per board).
- Comments, presentation mode, voting, timers.
- Touch-first drawing on tablets (mouse and trackpad first; basic touch pan and zoom only).
- Diagram types from code other than flowcharts.

## 3. Decisions

| Topic | Decision |
|---|---|
| Module | New module **Whiteboards** ("Quadros" in the UI), table prefix `wbd`. Not "Boards": the planned [Projects](../2026-12-06-projects-module/README.md) module uses that word for its kanban boards. |
| Rendering | **Canvas 2D, our own engine.** Chosen over SVG/HTML for the room to grow in item count. Accepted costs: our own hit-testing, text layout and editing, high-density screens, and a second renderer for SVG export. |
| Model first | The board is a JSON document (§4). The engine reads and changes the model through commands; the canvas only draws it. The SVG exporter, the code converter and MCP work on the same model. |
| Rich text | From the first text step: inline bold, italic, underline, strike, code, link, color and highlight, plus bulleted and numbered lists. The inline format reuses Notes' text runs (`{ text, marks }`, [blocks](../../modules/notes/en/blocks.md)), without comments. |
| Text editing | While editing, an HTML editor sits exactly over the item; on leaving, the canvas draws the text again with our layout. Both must break lines the same way, so the text does not jump. |
| Code → board | Mermaid's **flowchart syntax, our own parser in C#**; Mermaid's library is not used. Our extras go through what Mermaid already has (`style`, `classDef`, `:::class`, `A@{ shape: … }`, `%%` comments), so our code stays valid Mermaid. It grows as needed. |
| Automatic layout | **MSAGL** (Microsoft Automatic Graph Layout, MIT) only computes positions for code → board; the board stays ours. |
| Where code → board runs | **In the backend**, so MCP can use it without a browser; the web app calls the same endpoint. |
| Saving | Autosave a few seconds after a change, whole document with a version number (optimistic concurrency). `ponytail:` whole-document saves; send changes instead if large boards make saving slow. |

## 4. Board model

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 3,
      "style": { "fill": "yellow" },
      "text": [{ "type": "paragraph", "content": [{ "text": "Idea", "marks": [{ "type": "bold" }] }] }] },
    { "id": "…", "type": "connector",
      "from": { "item": "…", "anchor": "right" }, "to": { "item": "…", "anchor": "auto" },
      "routing": "elbow", "label": [/* rich text */], "style": { "endArrow": "triangle" } }
  ]
}
```

- **Item types**: `shape` (rectangle, rounded, ellipse, diamond, triangle, and more over time), `sticky`,
  `text`, `connector`, `frame`, `image`, `pen`, `group`.
- Every item has a stable id, a position, a size, a rotation and an order (`z`). Frames and groups list
  their children.
- Connectors point at items (`from`/`to` with an anchor), not at coordinates, so moving a shape drags its
  connectors along, and code can generate them.
- Colors are Pandora tokens or palette names, not hex, so boards follow the theme; a custom hex is
  allowed.
- `version` is the format version; a change to the format ships a migration in the front.

## 5. Engine (client-web)

In `client-web/src/modules/whiteboards/engine`, plain TypeScript without React:

| Part | Does |
|---|---|
| Model and commands | Every change is a command (add, move, resize, restyle, edit text, reorder, group…) with its inverse. Undo and redo walk the stack. |
| Viewport | Pan, zoom (to the cursor), screen ↔ board coordinates, high-density screens. |
| Renderer | Draws only what is in view, item by item, then the selection and handles. |
| Hit-testing | Which item is under a point, inside shapes, near lines and curves, in a marquee, through the spatial index (§6). |
| Text layout | Breaks rich text into lines with the canvas' text measuring; the same code positions the HTML editor. |
| Connector routing | Straight, curved and elbow (orthogonal, avoiding the two end shapes). |
| SVG exporter | Draws the same model as SVG. |

React wraps the engine: toolbar, style panel, board list, the text editor overlay.

The model, commands, text layout, hit-testing and routing are covered by Vitest; what the canvas shows is
checked in the browser.

## 6. Fluidity

The board must never feel stuck. These budgets are part of "done" for every engine step (Q1–Q5).

### Budgets

Measured on a generated board of **5,000 items** (shapes, sticky notes with rich text, connectors), in
Chrome on the user's machine:

| Action | Budget |
|---|---|
| Pan, zoom, drag one or many items, resize | 60 frames per second (at most 16 ms per frame), no visible stutter |
| Typing in an item | Each key shows at once; the item reflows within the same frame |
| Opening the board | Usable in under 1 s |
| Autosave, undo, redo | Never freezes the board |

A step whose budget fails is not done.

### How

- **Draw only when something changed**, on `requestAnimationFrame`, never in a loop or on every mouse
  event.
- **Two canvas layers**: the scene, and on top the interaction layer (selection, handles, the item being
  dragged, guides). Dragging redraws the top layer; the scene redraws only when it changes.
- **Only what is in view** (culling), with a **spatial index** from Q1 for drawing and for finding the
  item under the mouse.
- **Level of detail**: zoomed far out, text becomes lines and small items become plain shapes.
- **Cached text layout**: an item's lines are computed when its text, width or style changes, not on
  every frame.
- **Cached drawings**: items that are costly to draw (rich text, pen strokes) are kept as bitmaps and
  redrawn only when they or the zoom level change.
- **Saving off the hot path**: the document is serialized when the board is idle, and in a Web Worker if
  it measures slow.
- **Commands keep small inverses**: undo stores what changed, never a copy of the board.

### Checking

- A board generator (5,000 items, and a 20,000 stress board) lives with the engine tests.
- At the end of each engine step, the budgets are measured with the browser's performance panel and the
  numbers go to the project README.

## 7. Steps

| Step | What | Done when |
|---|---|---|
| Q1 | Module (backend: boards list, board document, versioning; web: list and board page). Engine: viewport, renderer, shapes and sticky notes with plain text, select (click, marquee, multiple), move, resize, rotate, delete, undo/redo, autosave | A board is created, filled and reopened as it was; undo/redo across every action; engine tests; §6 budgets met |
| Q2 | Rich text in every item that holds text: inline marks, lists, the editor overlay, keyboard shortcuts | Text edits and reads back the same; no jump between editing and drawing; layout tests; §6 budgets met |
| Q3 | Connectors: attached to items, straight/curved/elbow, arrowheads, labels with rich text, re-routing when items move | Moving a shape keeps its connectors right; routing tests; §6 budgets met |
| Q4 | Frames, groups, order, align and distribute, snapping guides, copy/paste (inside and between boards), duplicate, shortcuts | §6 budgets met |
| Q5 | Images (upload, paste, drag in; stored like Notes media), pen, minimap | §6 budgets met, with images and pen strokes on the test board |
| Q6 | Export PNG, SVG and PDF (whole board, a frame, the selection); templates (a few built in, and "save board as template") | Exports match the board |
| Q7 | Code → board: C# parser for the flowchart subset (nodes, shapes, edges, labels, direction, `style`/`classDef`, `@{ shape }`), MSAGL layout, endpoint that adds the result to a board inside a frame; "Paste code" in the web app | Parser tests; a flowchart pasted in the web app becomes editable items |
| Q8 | MCP tools (list, read, create, rename, archive boards; read items as text; add sticky/text/shape; edit text; move; delete; **add a diagram from code**) and the module's OData sets | MCP and OData integration tests; Claude Code draws a diagram on a board in staging |
| Q9 | Stable docs | Module docs (overview, architecture, data model, API, status) and the index |

The first board usable day to day comes after Q1–Q3.

## 8. Backend

- Tables (to detail in Q1): `wbd001_board` (name, archived, thumbnail, dates), `wbd002_board_content`
  (the document as `jsonb`, version), and in Q5 the image blobs like Notes' media; in Q6 templates.
- Permissions: `whiteboards.boards.read/create/update/delete`, `whiteboards.templates.*` in Q6.
- Version history of a board (like Notes pages) is left for later; the document's version number is only
  for concurrency.

## 9. Stable docs to update (Q9)

- `docs/modules/whiteboards/` with README, `en/` and `pt-BR/` topic files, as every module.
- The [documentation index](../../README.md); [MCP server](../../architecture/en/mcp-server.md) (the new
  tools); the OData doc if it exists by then.
- This project's README and the [projects index](../README.md).
