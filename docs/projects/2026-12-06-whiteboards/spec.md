# Whiteboards: spec

[Summary](README.md) · [Português](spec.pt-BR.md)

## 1. Goal

A whiteboard of our own, as complete as the ones the user pays for today: an infinite board with
shapes, sticky notes, rich text, connectors, frames, images and pen; every kind of diagram (flowcharts,
org charts, mind maps, BPMN, UML, ER, swimlanes…), drawn by hand from shape libraries or generated from
code in Mermaid's syntax; presented as slides and exported to PNG, SVG and PDF; and used by agents through
MCP as well as by people.

Built from scratch: our own engine on Canvas 2D, no whiteboard library. The experience may take
inspiration from existing whiteboards; the look is Pandora's ([DESIGN.md](../../../client-web/DESIGN.md)).

It is built inside Pandora like any module, but it may later become a product of its own, sold apart and
embedded in Pandora (§3, "Product later"). It is built to grow: a new item type, shape or diagram kind is
one self-contained addition (§5), and user plugins may come one day on the same seams.

## 2. Scope

In: everything in §7's steps.

Out, until there is a need:

- Real-time collaboration and sharing (one user per board).
- Comments, voting, timers.
- Touch-first drawing on tablets (mouse and trackpad first; basic touch pan and zoom only).
- User plugins: the registries (§5) are the seam they would use, but there is no plugin loading,
  sandbox or store.

## 3. Decisions

| Topic | Decision |
|---|---|
| Module | New module **Whiteboards** ("Quadros" in the UI), table prefix `wbd`. Not "Boards": the [Projects](../2026-12-06-projects-module/README.md) module uses that word for its kanban boards. |
| Product later | The engine (`modules/whiteboards/engine`) imports nothing from Pandora: no app code, no antd, no i18n, no query client. Pandora talks to it through one host interface (§5). The backend module depends on no other module, only on the shared kernel and tars. Splitting it out later means moving folders, not rewriting. |
| Extensible by design | Item types, shapes and code-to-board diagram kinds are each **registered**, never `switch`ed on in the core. Adding one is one definition in one place, and the built-in ones are registered the same way a plugin would be. |
| Agent first | Every step ships the MCP tools for what it builds, so an agent can use the board from Q1 on, and the JSON model is exercised by a second client from the start. |
| Rendering | **Canvas 2D, our own engine.** Chosen over SVG/HTML for the room to grow in item count. Accepted costs: our own hit-testing, text layout and editing, high-density screens, and a second renderer for SVG export. |
| Model first | The board is a JSON document (§4). The engine reads and changes the model through commands; the canvas only draws it. The SVG exporter, the code converter and MCP work on the same model. |
| Rich text | From the first text step: inline bold, italic, underline, strike, code, link, color and highlight, plus bulleted and numbered lists. The inline format reuses Notes' text runs (`{ text, marks }`, [blocks](../../modules/notes/en/blocks.md)), without comments. |
| Text editing | While editing, an HTML editor sits exactly over the item; on leaving, the canvas draws the text again with our layout. Both must break lines the same way, so the text does not jump. |
| Diagrams | Two ways, both growing over time. **By hand**: shape libraries (flowchart, org chart, mind map, BPMN, UML, ER, swimlanes) and a template for each. **From code**: Mermaid's syntax, one diagram kind at a time: flowchart first, then sequence, class, state, ER, mind map and org chart (a tree-laid flowchart). |
| Code → board | **Our own parsers in C#**; Mermaid's library is not used. One parser and one layout per diagram kind, registered by the diagram's first keyword (`flowchart`, `sequenceDiagram`…). Our extras go through what Mermaid already has (`style`, `classDef`, `:::class`, `A@{ shape: … }`, `%%` comments), so our code stays valid Mermaid. |
| Automatic layout | **MSAGL** (Microsoft Automatic Graph Layout, MIT) computes positions for graph diagrams (flowchart, class, state, ER); sequence diagrams, mind maps and trees use their own small layouts. The board stays ours. |
| Where code → board runs | **In the backend**, so MCP can use it without a browser; the web app calls the same endpoint. |
| Presentation | Frames are slides: present mode shows them in order, full screen, moving with the arrow keys and the mouse, with the frame order editable. |
| Saving | Autosave a few seconds after a change, whole document with a version number (optimistic concurrency). `ponytail:` whole-document saves; send changes instead if large boards make saving slow. |

## 4. Board model

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 3,
      "style": { "fill": "yellow" },
      "text": [{ "type": "paragraph", "content": [{ "text": "Idea", "marks": [{ "type": "bold" }] }] }] },
    { "id": "…", "type": "shape", "shape": "bpmn.task", "x": 300, "y": 0, "w": 160, "h": 80,
      "rotation": 0, "z": 4, "style": { "fill": "blue" }, "text": [/* rich text */] },
    { "id": "…", "type": "connector",
      "from": { "item": "…", "anchor": "right" }, "to": { "item": "…", "anchor": "auto" },
      "routing": "elbow", "label": [/* rich text */], "style": { "endArrow": "triangle" } }
  ]
}
```

- **Item types**: `shape`, `sticky`, `text`, `connector`, `frame`, `image`, `pen`, `group`. Each type owns
  its own fields beside the common ones.
- **Shapes** are named from a shape library, with a namespace: `basic.rectangle`, `basic.diamond`,
  `flowchart.decision`, `bpmn.task`, `uml.class`, `org.person`… A shape defines its outline, its anchors
  and where its text goes.
- Every item has a stable id, a position, a size, a rotation and an order (`z`). Frames and groups list
  their children; a frame's slide order is a field of the frame.
- Connectors point at items (`from`/`to` with an anchor), not at coordinates, so moving a shape drags its
  connectors along, and code can generate them.
- Colors are Pandora tokens or palette names, not hex, so boards follow the theme; a custom hex is
  allowed.
- **Unknown is kept**: an item of a type or shape the engine does not know (a newer version, a future
  plugin) is kept as it is, drawn as a placeholder box and saved back untouched.
- `version` is the format version; a change to the format ships a migration in the front.

## 5. Engine (client-web)

In `client-web/src/modules/whiteboards/engine`, plain TypeScript without React:

| Part | Does |
|---|---|
| Host interface | What the engine needs from outside, passed in at start: theme colors and fonts, loading images, saving the document, opening a link. Pandora is one host; a standalone product would be another. |
| Item type registry | One definition per item type, in its own folder: default fields, draw, hit-test, bounds, anchors, text slots, resize rules, SVG export, and what the toolbar and style panel offer for it. The core loops over the registry; it never names a type. |
| Shape registry | One definition per shape (outline path, anchors, text area), grouped in libraries. A new shape, or a whole library, is a list of definitions. |
| Model and commands | Every change is a command (add, move, resize, restyle, edit text, reorder, group…) with its inverse. Undo and redo walk the stack. Commands are generic over item fields, so a new type needs no new command to be moved, styled or deleted. |
| Viewport | Pan, zoom (to the cursor), screen ↔ board coordinates, high-density screens. |
| Renderer | Draws only what is in view, item by item through the registry, then the selection and handles. |
| Hit-testing | Which item is under a point, inside shapes, near lines and curves, in a marquee, through the spatial index (§6). |
| Text layout | Breaks rich text into lines with the canvas' text measuring; the same code positions the HTML editor. |
| Connector routing | Straight, curved and elbow (orthogonal, avoiding the two end shapes). |
| SVG exporter | Draws the same model as SVG, through each type's SVG export. |

React wraps the engine: toolbar, style panel, board list, the text editor overlay, present mode. The
toolbar and style panel are built from the registries, so a new type shows up without touching them.

Adding an item type means: a folder under `engine/items/<type>/` with its definition, its tests, its
i18n labels, and its MCP description; registering it in one list. The same goes, smaller, for a shape
or a shape library.

The model, commands, registries, text layout, hit-testing and routing are covered by Vitest; what the
canvas shows is checked in the browser.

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

Every step also ships the MCP tools for what it builds, with integration tests.

| Step | What | MCP | Done when |
|---|---|---|---|
| Q1 | Module (backend: boards list, board document, versioning; web: list and board page). Engine: host interface, item and shape registries, viewport, renderer, basic shapes and sticky notes with plain text, select (click, marquee, multiple), move, resize, rotate, delete, undo/redo, autosave | List, read (items as text), create, rename, archive boards; add, move, restyle and delete items | A board is created, filled and reopened as it was; undo/redo across every action; an agent fills a board; engine tests; §6 budgets met |
| Q2 | Rich text in every item that holds text: inline marks, lists, the editor overlay, keyboard shortcuts | Edit an item's text (rich text) | Text edits and reads back the same; no jump between editing and drawing; layout tests; §6 budgets met |
| Q3 | Connectors: attached to items, straight/curved/elbow, arrowheads, labels with rich text, re-routing when items move | Connect two items, edit or remove a connector | Moving a shape keeps its connectors right; routing tests; §6 budgets met |
| Q4 | Frames, groups, order, align and distribute, snapping guides, copy/paste (inside and between boards), duplicate, shortcuts | Frames and groups, align | §6 budgets met |
| Q5 | Images (upload, paste, drag in; stored like Notes media), pen, minimap | Add an image from an uploaded file | §6 budgets met, with images and pen strokes on the test board |
| Q6 | Export PNG, SVG and PDF (whole board, a frame, the selection); present mode (frames as slides); templates (a few built in, and "save board as template") | Export a board or a frame; create from a template | Exports match the board; a board presents frame by frame |
| Q7 | Shape libraries: flowchart, org chart, mind map, BPMN, UML, ER, swimlanes; a template for each | Shapes are named by library, already covered | Each library draws, exports and connects like the basic shapes |
| Q8 | Code → board, flowchart: C# parser (nodes, shapes, edges, labels, direction, `style`/`classDef`, `@{ shape }`), MSAGL layout, endpoint that adds the result to a board inside a frame; "Paste code" in the web app | **Add a diagram from code** | Parser tests; a flowchart pasted in the web app, or sent by an agent, becomes editable items |
| Q9 | More diagram kinds from code, one at a time, each with its parser and layout: sequence, class, state, ER, mind map, org chart | Same tool, more kinds | Parser and layout tests per kind |
| Q10 | The module's OData sets | — | OData integration tests; Claude Code draws a diagram on a board in staging |
| Q11 | Stable docs | — | Module docs (overview, architecture, data model, API, status) and the index |

The first board usable day to day comes after Q1–Q3. Q9's kinds can be taken in any order, as needed.

## 8. Backend

- Tables (to detail in Q1): `wbd001_board` (name, archived, thumbnail, dates), `wbd002_board_content`
  (the document as `jsonb`, version), and in Q5 the image blobs like Notes' media; in Q6 templates.
- The module depends only on the shared kernel and tars, never on another module (§3, "Product later").
- Diagram parsers are registered by the diagram's first keyword; the endpoint and the MCP tool pick the
  parser from the code, so a new kind needs no new endpoint or tool.
- MCP tools that change a board go through the same document update as the API, with the same version check,
  so an agent and an open browser tab do not overwrite each other silently.
- Permissions: `whiteboards.boards.read/create/update/delete`, `whiteboards.templates.*` in Q6.
- Version history of a board (like Notes pages) is left for later; the document's version number is only
  for concurrency.

## 9. Stable docs to update (Q11)

- `docs/modules/whiteboards/` with README, `en/` and `pt-BR/` topic files, as every module, including how
  to add an item type, a shape library and a diagram kind.
- The [documentation index](../../README.md); [MCP server](../../architecture/en/mcp-server.md) (the new
  tools); the OData doc if it exists by then.
- This project's README and the [projects index](../README.md).
