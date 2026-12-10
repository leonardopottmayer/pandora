[← Whiteboards](../README.md) · [Português](../pt-BR/overview.md)

# Overview

## Concepts

| Concept | What it is |
|---|---|
| **Board** | A user's infinite canvas: a name, its document, a version that grows with every save, and a picture of it. Can be archived. |
| **Template** | A board with `kind = template`: kept out of the board list, used to start new boards. Built-in ones come with the module. |
| **Document** | `{ "version": 1, "items": [...], "board": {...} }`, the whole board as JSON. The canvas only draws it. |
| **Item** | Anything on the board: `sticky`, `text`, `shape`, `connector`, `frame`, `group`, `swimlane`, `image`, `pen`, `icon`, `code`, `grid`, `card`. Every item has `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z` and its type's own fields. |
| **Shape library** | A named set of shapes (`basic`, `flowchart`, `org`, `mindmap`, `bpmn`, `uml`, `er`, `dfd`, `vsm`, `ai`); a shape is `library.name`. |
| **Slide** | A frame, in present mode. |
| **Layer** | A named set of items that hide and lock together; every board has the base layer. |
| **Version** | An earlier state of the board's document, kept by the history; it may have a name. |

## Rules

- **Unknown is kept.** An item of a type or shape the engine does not know, or a field it does not know, is kept as
  it is and drawn as a placeholder, so a newer document never loses data in an older client.
- **One document, one version.** The web saves the whole document with the version it read; a stale version is
  refused (409 `Whiteboards.VersionConflict`). MCP edits items one by one and retries once on a conflict.
- **Containers.** An item names its frame, group or swimlane with `parent`. Moving a container moves its contents;
  deleting it deletes them and their connectors in one step. A frame has no parent; a swimlane's parent can only be a
  frame; a connector's parent can only be a group; a group always has a member; no cycles.
- **Connectors follow.** A connector's ends are attached to items or free; it has no box of its own. Deleting an item
  deletes its connectors in the same step.
- **Images belong to the user**, not to a board: any of their boards shows the same image id.
- **Limits.** 50,000 items per board, 20,000 characters of text per item, 5,000 points per pen stroke, 20 lanes per
  swimlane, 20 MB per image.

## Items

- **Text:** `text` is a subset of the Notes block format: `paragraph`, `bulleted`, `numbered` (lists nest in
  `children`, 3 levels) and the marks bold, italic, underline, strike, code, link, color, highlight. A plain string is
  read as plain text. `align` (left, center, right) is a style field. The web edits it with a TipTap editor of its own
  (`components/text/`); the canvas draws it (`engine/textLayout.ts`).
- **Sticky notes and shapes:** `fill`, `fillOpacity` (0.1 to 1), `stroke`, `fontSize` (s, m, l, xl, or `auto`: the
  biggest size that fits, never under 10 px; every sticky note starts on `auto`), `font` (sans, serif, mono, hand),
  `align` and `valign` (top, middle, bottom); colors are the board palette (white, gray, black, yellow, orange, red,
  pink, purple, blue, cyan, green, lime), mapped to the theme, or a `#rrggbb` hex. Sticky notes have ready sizes
  (S, M, L, square or wide 3:2). The handwriting font is Caveat (SIL Open Font License), bundled with the web.
- **Free text** (`text`): text with no box drawn, `fill` `none` by default; it is as tall as its text and grows
  while typing; left empty, it is deleted. Tool T.
- **Lock:** `locked: true` on any item but a group. A locked item can be selected and unlocked (Ctrl+Shift+L), but
  not moved, resized, edited, styled, deleted or grouped, and a marquee skips it. Only the web enforces it; MCP reads
  and sets it.
- **Copy and paste style** (Ctrl+Alt+C, Ctrl+Alt+V): the style of the first selected item, pasted on the keys each
  item supports, one undo step.
- **Basic shapes:** rectangle, rounded, ellipse, diamond, triangle, star, the arrows (right, left, both), pentagon,
  hexagon, octagon, parallelogram, trapezoid, cylinder, cloud, cross, speech bubble, the braces (left, right) and
  chevron. The toolbar keeps the first five; all are in "More shapes".
- **Shape libraries:** the catalog (names, default sizes and colors, sections) is `Domain/Shapes/shapes.json`, which
  the engine's tests read too. Some shapes have **sections**, rich text by key next to the main `text`
  (`uml.class`: `attributes`, `methods`; `er.entity`: `attributes`; `org.person`: `role`…), drawn in compartments
  that share the height by their lines; a double-click edits the one under the pointer. "More shapes" opens the
  libraries with a search; the last one used stays on the toolbar.
- **Connectors:** a button swaps the ends. Ends are `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) or a free point
  `{ x, y }`, never another connector. `routing` is `straight`, `curved` or `elbow`; `label` is rich text. Style:
  `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` and `endArrow` (none, arrow,
  triangle, circle, diamond, the open `triangle-open`, `circle-open`, `diamond-open` for UML, and the crow's foot
  `er-one`, `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` for ER). With the select tool, hovering an item
  (or selecting one) shows its anchors; dragging from one draws a connector, and a click on one (quick add) puts a
  copy of the item (same type, shape, size and style, no text) on that side, 80 units away and past anything in the
  way, connected and in text editing; hovering the anchor shows the copy faded first. Not for locked items,
  containers or images.
- **Bending:** `waypoints` (board points `[x1, y1, …]`, at most 50) are the bends a connector passes through. A
  selected connector shows a small handle in the middle of each stretch (of an elbow, each inner run, which moves
  sideways) and one on each bend: dragging a middle adds a bend, dragging a bend moves it (snapping like items),
  a double-click removes it, "Remove the bends" in the style panel removes them all. A new routing drops them. They
  stay put when an end item moves and move with the connector when both its ends move.
- **Line jumps:** with `board.lineJumps` on (board menu), a straight or elbow connector draws a small arc where it
  crosses a connector below it (lower `z`); curves cross without one. Exports draw them too.
- **Mind maps and trees:** sticky notes, shapes and free text can be nodes of a tree. A node names its parent with
  `treeParent`; the root keeps the tree's `treeLayout`: `right` (mind map to the right), `both` (mind map on both
  sides, each child of the root on the side it sits) or `down` (org chart). The lines between nodes are drawn by the
  engine from the tree, never stored. After any change every tree is laid out again in the same undo step: levels 80
  apart across (60 down), siblings 20 apart, in their order on the cross axis (dragging a node up or down reorders
  it). With one item selected, **Tab** adds a child (a lone item becomes a root: `down` for `org.*` shapes, `right`
  otherwise); while editing a node's text, **Tab** ends it and adds a child, **Enter** a sibling, **Shift+Enter** is a
  new line, and inside a list the keys keep their usual meaning; what is typed while the next node opens goes into
  it. A new node copies its parent's shape, size and style (a mind map's root gives `mindmap.topic`, a topic
  `mindmap.subtopic`), and in `right` and `both` each child of the root takes the next branch color (blue, green,
  orange, purple, red, cyan, pink, lime, yellow) as `stroke`, which the nodes below keep. The circle on a node's outer
  side collapses its subtree (`collapsed: true`) and then shows how many nodes it hides. Dropping a node on another
  makes it that node's child; dragging it well away from its tree takes it out. Deleting a node deletes its
  subtree; copying one copies its subtree, and a copied node whose parent stays behind becomes a root. The style
  panel changes a selected root's layout; turning to `both` sends every other child of the root to the left.
- **Frames:** a box with a `title` (≤ 200 characters) and `style.fill` (a color or `none`), no rotation, drawn below
  every other item. An item joins the frame its center is dropped in and leaves it when dragged out. A frame's
  `order` sets its place as a slide; frames without one follow by position. The frame tool offers ready sizes (A4,
  Letter, 16:9, 4:3, 1:1, phone, tablet, desktop), placed with a click, and the style panel resizes a frame to one.
- **Board settings:** `board.background` (a palette color or `#rrggbb`; none follows the theme), `board.view`
  (`{ x, y, w, h }`, the area a board opens on; none fits the content) and `board.lineJumps`, from the board menu. They are saved with
  the board but are not undone with Ctrl+Z.
- **Groups:** only `id`, `type`, `z` and an optional `parent`; the box is its members'. Ctrl+G and Ctrl+Shift+G.
- **Swimlanes:** a pool with a `title`, a `direction` (`horizontal`: lanes are rows, `vertical`: columns) and `lanes`
  (`{ title, size }`, sizes relative, so resizing the pool scales them). It holds the items dropped in its lanes; a
  lane's items are found by position. Dragging the line between two lanes resizes them; a double-click renames the
  pool or a lane.
- **Images:** `image` (the id) and `name`. PNG, JPEG, GIF or WebP, measured upright (EXIF); a WebP preview of at most
  1024 px is made for bigger ones, and the canvas loads the original only when drawing it bigger than that. Added by
  the toolbar button, paste or drop; corner resize keeps proportions unless Shift is held.
- **Icons:** `icon` names a general icon (`lucide:<name>`, from Lucide) or a technology logo
  (`simple:<slug>`, from a curated set of Simple Icons). An icon is square (64 by default), keeps its proportions,
  takes connectors and has a label under it (`text`, one line per paragraph). A general icon is drawn with
  `style.stroke` (default `black`); a logo is filled with `style.fill`, its brand color when placed, which the style
  panel changes and puts back ("Brand color"). A logo too close to the canvas color is drawn in ink so it stays
  visible. Both sets load on first use, one chunk each; "More shapes" searches shapes, icons and logos in one box,
  and a click places the picked icon. The names and their licenses are in `client-web/src/modules/whiteboards/icons/LICENSES.md`.
- **Pen:** `points` is a flat list `x0, y0, x1, y1, …` relative to the item's box (0 to 1), so resizing scales the
  stroke; `stroke` and `strokeWidth`. The pen smooths while drawing and simplifies when the stroke ends; the eraser
  removes whole strokes it touches.
- **Find and the list:** Ctrl+F opens a find bar that searches the text, titles and labels of what is shown (case
  and accents left out), in reading order; Enter and Shift+Enter step through the matches, each one centered and
  outlined, and a match under a collapsed node opens its branch. The "List" panel shows the board in reading order
  (frames in presenting order, then the rest top to bottom, a connector under its start); a click centers the item.
- **Links:** any item but a group or connector may have a `link`: a URL (`https`, `http`, `mailto`) or
  `item:<id>`. A small mark in the item's top-right corner follows it (Ctrl+click on the item too): a URL opens in a new
  tab, an item link centers and selects the target and shows "Back" (Alt+←). A link to a deleted item is struck
  through. "Copy link" gives the board's address with `?item=<id>`, which opens the board on that item.
- **Layers:** `board.layers` names sets of items that hide and lock together; the base layer is always there.
  They do not change what is drawn on top (that stays `z`). A hidden layer is not drawn, hit, selected, found or
  exported; a locked one cannot be moved or edited. New items go to the active layer; deleting a layer moves its items
  to the base.
- **Board file:** "Export board file" saves a `.board.json` with the document and its images in base64 (a
  warning past 50 MB); "Import board" on the list creates a new board from one, uploading the images again.
- **Code blocks:** `code` (plain text, at most 20,000 characters), `language` (one of 22, `plaintext` when
  absent), `style.lineNumbers` and `style.codeTheme` (`board`, which follows the board's light or dark, or `dark`).
  Colors come from highlight.js, loaded on the first code block; the height follows the lines. Double-click opens a
  plain editor over the block (Tab and Shift+Tab indent, Esc or a click outside ends it).
- **Grids:** `title`, `cells` (rows of `{ text, fill }`, rich text, at most 50 rows by 20 columns), `columns`
  (proportions, so resizing keeps them) and `header` (the first row tinted). Rows grow with their text.
  Tab and Shift+Tab move between cells while typing, Enter to the cell below. Clicking a selected grid picks a cell:
  the style panel then adds or removes its row or column and sets its fill. Dragging a column line resizes it.
- **Flip cards:** front `text`, `back`, `flipped` and `style.backFill`. The round button in the corner turns
  the card (one undo step); double-click edits the side shown. Find matches either side and turns a card whose match
  is only on its back.
- **History:** the board keeps earlier states of itself: one every 10 minutes of editing, one before every change
  an agent makes (at most one a minute), one before every restore, and the ones saved by hand with a name. The clock
  button in the header opens them, newest first (the same source within an hour shows as one row until opened). A
  row shows that state on the canvas, read-only (pan, zoom, find, the list, select all and copy), with "Restore" and
  "Back to current"; the live board underneath keeps its unsaved changes. Restoring waits for the board to be saved,
  keeps the board as it was, and opens the restored one with an empty undo stack. The 100 newest unnamed states are
  kept; named ones always.

## Screens

- **Board list** (`/whiteboards`): thumbnails (the board's picture), new board, rename, archive, delete; archived
  boards apart.
- **New board:** a gallery with blank, the built-in templates (Brainstorm, Retrospective, Kanban, Weekly plan,
  Flowchart, Org chart, Mind map, BPMN process, UML class diagram, ER diagram, Cross-functional flowchart, Venn
  diagram, Fishbone, T-chart, Decision tree, Concept map, Data flow diagram, Cloud architecture; named by
  the UI language) and the user's own, which are opened, renamed and deleted from there.
- **Board** (`/whiteboards/:id`): the toolbar on the left, the style panel over the selection, the minimap bottom
  right (shown or hidden, kept in the browser), the header with present, find, and the List, History, Layers and
  Frames panels on the right, undo and redo, and the board menu (export, board file, "Save as template", the board
  settings). While resizing, the size shows under the item.
- **Clipboard:** copy, cut and paste go through the system clipboard, the items as JSON under
  `application/x-pandora-whiteboard` plus their plain text, so they paste between boards and tabs; plain text from
  elsewhere becomes a sticky note. Ctrl+D and Alt+drag duplicate.
- **Export** (Ctrl+Shift+E): the whole board, the selected frame or the selection, with a 40-unit margin, always in
  the light theme. PNG at 1x, 2x or 4x (at most 8,192 px a side), transparent or not; SVG (images embedded); PDF (one
  page per frame in presenting order, or one page).
- **Present mode** (Ctrl+Enter): full screen, one frame at a time fit to the screen; →, ↓, Space, Page Down, Enter or a
  click go forward, ←, ↑, Page Up, Backspace back, Home and End, Esc leaves; read-only, links open. The frames panel
  reorders the slides by dragging.
- **Picture:** the web keeps a PNG of the board (at most 2,048 px, light theme), taken when idle after saves (at most
  once a minute), when a board opens with a stale one, and when leaving with one pending. It is the list's thumbnail
  and what an agent sees.

## Shortcuts

`?` shows them on the board.

| Keys | What |
|---|---|
| V, N, T, R, O, D, C, F, P, E | Select, sticky note, text, rectangle, ellipse, diamond, connector, frame, pen, eraser |
| Ctrl+C, Ctrl+X, Ctrl+V, Ctrl+D | Copy, cut, paste, duplicate |
| Ctrl+G, Ctrl+Shift+G | Group, ungroup |
| Ctrl+], Ctrl+[, Ctrl+Shift+], Ctrl+Shift+[ | Forward, backward, to front, to back |
| Ctrl+Z, Ctrl+Shift+Z | Undo, redo |
| Ctrl+A, Delete, Enter | Select all, delete, edit text |
| Arrows | Nudge |
| Space (hold) | Pan |
| +, −, 0, 1 | Zoom in, out, 100 %, fit |
| Alt (hold) | No snapping |
| Ctrl+Shift+L | Lock or unlock |
| Ctrl+Alt+C, Ctrl+Alt+V | Copy style, paste style |
| Click an anchor | Quick add: a connected copy on that side |
| Double-click a bend | Remove it |
| Ctrl+Shift+E, Ctrl+Enter | Export, present |
| Tab | Add a child to the selected item (a tree node, or a new tree) |
| Tab, Enter (editing a node) | Next node: a child, a sibling |
| Click a node's circle | Collapse or expand its subtree |
| Ctrl+F, Enter, Shift+Enter | Find, next match, previous match |
| Ctrl+click, Alt+← | Follow an item's link, back to where the link was followed |
