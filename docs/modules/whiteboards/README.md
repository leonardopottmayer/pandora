# Whiteboards Module

> A whiteboard of our own ("Quadros"): an infinite board of shapes and sticky notes, edited in the browser and by
> agents through MCP, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: Q1 to Q7 built** (boards, engine base, basic shapes and sticky notes, selection, undo, autosave, MCP
> tools; rich text; connectors; frames, groups, arranging and the clipboard; images, pen and minimap; export, present
> mode and templates; shape libraries and swimlanes).
> The full documentation comes with step Q11; until then the [project](../../projects/2026-12-06-whiteboards/README.md)
> and its [Q1 contract](../../projects/2026-12-06-whiteboards/contracts/q1-contract.md) describe it.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`, tables `wbd001_board` (name, item
  count, archive, `kind` board or template, the last picture's storage key, version and area), `wbd002_board_content` (the JSON document and its version), `wbd003_image` (uploaded images: name,
  type, size, pixels, original and preview storage keys) and `wbd004_file_blob` (their bytes, through the shared
  `IFileStorage`). Depends on no other module.
- **Document:** `{ "version": 1, "items": [...] }`; every item has `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z`
  and its type's own fields. Unknown types and fields are kept as they are.
- **Text:** `text` is a subset of the Notes block format: `paragraph`, `bulleted`, `numbered` (lists nest in
  `children`, 3 levels) and the marks bold, italic, underline, strike, code, link, color, highlight; at most 20,000
  characters. A plain string is read as plain text. `align` (left, center, right) is a style field. The web edits it
  with a TipTap editor of its own (`components/text/`); the canvas draws it (`engine/textLayout.ts`).
- **Connectors:** `type: "connector"` has no `x`, `y`, `w`, `h` or `rotation`: its ends place it. An end is
  `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) or a free point `{ x, y }`; it never attaches to
  another connector. Top-level `routing` (`straight`, `curved`, `elbow`) and `label` (rich text); `style` has `stroke`,
  `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` and `endArrow` (none, arrow, triangle, circle,
  diamond, the open `triangle-open`, `circle-open`, `diamond-open` for UML, and the crow's foot `er-one`,
  `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` for ER). Deleting an item deletes its connectors in the same step, in the web (one undo) and through MCP.
  `_add_items` takes a `key` per item, so one call can add two shapes and the connector between them.
- **Frames and groups:** an item names the frame or group it is in with `parent`. A `frame` has a box, a `title`
  (≤ 200 characters) and `style.fill` (a color or `none`), no rotation and no parent; it is drawn below every other
  item. A `group` has only `id`, `type`, `z` and an optional `parent`: its box is its members'. A connector's parent
  can only be a group; no cycles; a group always has a member. Moving a frame moves its contents; deleting a frame or
  a group deletes its contents (and their connectors) in one step. In the web an item joins the frame its center is
  dropped in and leaves it when dragged out; Ctrl+G and Ctrl+Shift+G group and ungroup.
- **Shape libraries:** a shape's `shape` is `library.name`: `basic`, `flowchart`, `org`, `mindmap`, `bpmn`, `uml`,
  `er`. The catalog (names, default sizes and colors, sections) is `Domain/Shapes/shapes.json`, which the engine's
  tests read too; `whiteboards_list_shape_libraries` returns it. Some shapes have **sections**, rich text by key next to
  the main `text` (`uml.class`: `attributes`, `methods`; `er.entity`: `attributes`; `org.person`: `role`…), drawn
  from the left in compartments that share the height by their lines; a double-click edits the one under the pointer.
  In the web the "More shapes" button opens the libraries with a search; the last one used stays on the toolbar.
- **Swimlanes:** `type: "swimlane"`, a pool with a `title`, `direction` (`horizontal`: lanes are rows, `vertical`:
  columns) and `lanes` (`{ title, size }`, at most 20; sizes are relative, so resizing the pool scales them). Like a
  frame it holds the items that name it as `parent` and is grabbed by its title strips and border; its own parent can
  only be a frame, and it is not a slide. In the web an item dropped in a lane joins it; dragging the line between two
  lanes resizes them; a double-click renames the pool or a lane; the style panel switches rows and columns and adds or
  removes the last lane.
- **Clipboard:** copy, cut and paste go through the system clipboard, the items as JSON under
  `application/x-pandora-whiteboard` plus their plain text, so they paste between boards and tabs; plain text from
  elsewhere becomes a sticky note. Ctrl+D and Alt+drag duplicate.
- **Images:** `type: "image"` shows an uploaded image by its id (`image`) and keeps its file name (`name`). Images
  belong to the user, so any of their boards shows the same id. Upload: PNG, JPEG, GIF or WebP, at most 20 MB, measured
  upright (EXIF); a WebP preview of at most 1024 px is made when the image is bigger, and the canvas loads the original
  only when drawing it bigger than that. Bytes the shared ImageSharp processor (`Shared.Infrastructure/Images`) cannot
  read are refused with `Whiteboards.UnsupportedImage` (422). Bytes are never deleted yet. In the web: toolbar button,
  paste or drop; corner resize keeps proportions unless Shift is held.
- **Pen:** `type: "pen"` holds a stroke: `points` is a flat list `x0, y0, x1, y1, …` relative to its box (0 to 1, 4
  decimals, at most 5,000 points), so resizing scales it; `style.stroke` and `style.strokeWidth` (s, m, l). The pen (P)
  smooths while drawing and simplifies when the stroke ends; the eraser (E) removes whole strokes it touches.
- **Minimap:** bottom right, shown or hidden by a button (kept in the browser); clicking or dragging on it moves the
  view.
- **Export** (header menu, Ctrl+Shift+E): the whole board, the selected frame or the selection, with a 40-unit margin,
  always in the light theme. PNG at 1x, 2x or 4x (at most 8,192 px a side), transparent or not; SVG (each item's
  canvas drawing recorded as SVG elements by `engine/export/svgContext.ts`, images embedded); PDF (one JPEG page per
  frame in presenting order, or one page), written by `engine/export/pdf.ts`.
- **Present mode** (header button, Ctrl+Enter): full screen, one frame at a time fit to the screen; →, ↓, Space, Page
  Down, Enter or a click go forward, ←, ↑, Page Up, Backspace back, Home and End, Esc leaves; read-only, links open.
  A frame's `order` (a number) sets its place; frames without one follow by position. The frames panel reorders them
  by dragging (one undo step), goes to one and renames it.
- **Templates:** a template is a board with `kind = template`, kept out of the board list. Built-in ones (Brainstorm,
  Retrospective, Kanban, Weekly plan, Flowchart, Org chart, Mind map, BPMN process, UML class diagram, ER diagram,
  Cross-functional flowchart; named in English or Portuguese by the UI language) are JSON in
  the Application project's `Templates/`. "New board" shows a gallery (blank, built-in, the user's, which are opened,
  renamed and deleted from there); "Save as template" is on the board's menu.
- **Picture:** the web keeps a PNG of the board (at most 2,048 px, light theme), taken when idle after saves (at most
  once a minute), when a board opens with a stale one, and when leaving with one pending. It is the board list's
  thumbnail and what an agent sees (`whiteboards_get_board_picture`, which also cuts a frame out of it and says when
  the board changed since).
- **Saving:** the web sends the whole document with the version it read (`PUT …/content`); a stale version answers
  409 `Whiteboards.VersionConflict`. MCP edits items one by one (add, update, delete) and retries once on a conflict.
- **REST:** `/api/v1.0/whiteboards/boards` (list, create, get, rename, archive, unarchive, delete, save content);
  `/api/v1.0/whiteboards/images` (`POST` multipart `file` and optional `boardId`; `GET {id}` and `GET {id}/preview`
  serve the bytes to their owner, cached as immutable). API keys work, so an agent uploads with `curl`. Creating a
  board takes `templateId`; `POST boards/{id}/save-as-template`; `PUT`/`GET boards/{id}/picture` (multipart `file`,
  `version`, `x`, `y`, `w`, `h`; PNG, ≤ 2,048 px, ≤ 5 MB); `GET /api/v1.0/whiteboards/templates`.
- **MCP:** `whiteboards_list_boards`, `_get_board`, `_create_board`, `_rename_board`, `_archive_board`,
  `_unarchive_board`, `_delete_board`, `_add_items`, `_update_items`, `_delete_items`, `_align_items`,
  `_get_board_picture`, `_list_templates`, `_save_as_template`, `_list_shape_libraries` (`_create_board` takes
  `templateId`); guide topic
  `whiteboards`.
- **Frontend:** `client-web/src/modules/whiteboards`. The engine (`engine/`) is plain TypeScript on Canvas 2D and
  imports nothing from the app (an ESLint rule holds it); it talks to the page through `EngineHost`. Item types and
  shapes are registered (`registerItemType`, `registerShape`), so a new one is one definition.
- **Permissions:** `whiteboards.boards.*` and `whiteboards.templates.read` / `.create`, under the `whiteboards` feature
  flag.
