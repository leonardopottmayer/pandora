# Whiteboards: drawing on a board

A whiteboard is an infinite canvas of items. Read it with `whiteboards_get_board`, then add, change or
remove items with `whiteboards_add_items`, `whiteboards_update_items` and `whiteboards_delete_items`. Each
call changes only the items it names; the user may have the board open, and their edits stay.

## Coordinates

- `x` grows to the right, `y` grows **down**. Units are board units, about one pixel at 100% zoom.
- `x`, `y` is an item's top-left corner; `w`, `h` its size; `rotation` in degrees, clockwise.
- New items go on top of the others. A board starts empty around `0, 0`; on a board with items, place
  new ones beside them (read the board first) instead of on top.

## Items

| type | Default size | Fields |
|---|---|---|
| `sticky` | 200 × 200 | `text`, `fill` (yellow by default) |
| `shape` | the shape's own (160 × 100 for most `basic.*`) | `shape`, `text`, `sections`, `fill`, `stroke` |
| `text` | 240 wide; its height follows its text | `text`, `fill` (`none` by default) |
| `icon` | 64 × 64 | `icon`, `text` (its label), `stroke` or `fill` (see "Icons and logos") |

Shapes are named `library.name`: `basic.rectangle` (the default), `basic.rounded`, `basic.ellipse`,
`basic.diamond`, `basic.triangle`, `basic.star`, `basic.arrow-right`, `basic.arrow-left`, `basic.arrow-both`,
`basic.pentagon`, `basic.hexagon`, `basic.octagon`, `basic.parallelogram`, `basic.trapezoid`, `basic.cylinder`,
`basic.cloud`, `basic.cross`, `basic.speech-bubble`, `basic.brace-left`, `basic.brace-right`, `basic.chevron`,
and the libraries in "Shape libraries" below.

The three types also take:

- `align`: `left`, `center` (default) or `right`; `valign`: `top`, `middle` (default) or `bottom`;
- `font`: `sans` (default), `serif`, `mono` or `hand` (handwriting);
- `fontSize`: `s`, `m`, `l`, `xl` or `auto`. Sticky notes are `auto`: the text shrinks to fit the note. A size
  pins it;
- `fillOpacity`: 0.1 to 1, fading only the fill (text and border stay solid): overlapping circles of a Venn
  diagram, a highlight area behind other items. Frames and swimlanes take it too.

Any item but a group takes `locked: true`: the user then cannot move, edit or delete it in the web by accident
(backgrounds, titles, a template's structure). It does not stop you; `locked: false` unlocks it.

Colors: `white`, `gray`, `black`, `yellow`, `orange`, `red`, `pink`, `purple`, `blue`, `cyan`,
`green`, `lime`, or a hex `#rrggbb`. Prefer the names: they follow the user's light or dark theme.

## Text

`text` is either a plain string (a line break starts a new paragraph) or rich text: an array of blocks
in the format of Notes pages (topic `notes-blocks`), limited to what a board draws:

- blocks `paragraph`, `bulleted` and `numbered`; list items nest in `children`, at most 3 levels;
- runs `{ "text": "...", "marks": [...] }` with marks `bold`, `italic`, `underline`, `strike`, `code`,
  `link` (`attrs.href`: http, https or mailto), `color` and `highlight` (`attrs.color`: a color above);
- no headings, tables, images or other blocks; block ids are optional.

```json
[
  { "type": "paragraph", "content": [{ "text": "Launch", "marks": [{ "type": "bold" }] }] },
  { "type": "bulleted", "content": [{ "text": "Design" }],
    "children": [{ "type": "bulleted", "content": [{ "text": "review", "marks": [{ "type": "color", "attrs": { "color": "red" } }] }] }] },
  { "type": "numbered", "content": [{ "text": "Docs", "marks": [{ "type": "link", "attrs": { "href": "https://example.com" } }] }] }
]
```

`whiteboards_get_board` returns `text` as blocks plus `plainText`, the same text without formatting.
Lists are always drawn left-aligned; `align` applies to paragraphs. Text that does not fit ends with `…`.

## Connectors

A `connector` is a line between two ends. It has no `x`, `y`, `w` or `h`: its ends place it, and it follows
the items it is attached to when they move.

- `from` and `to`: `{ "item": "<id>", "anchor": "auto" }` (anchors `auto`, `top`, `right`, `bottom`, `left`;
  `auto` picks the side facing the other end) or a free point `{ "x": 0, "y": 0 }`. Connectors attach to
  stickies and shapes, not to other connectors.
- `routing`: `straight` (default), `curved` or `elbow` (horizontal and vertical segments).
- `label`: text, like an item's `text` (a string or blocks), drawn on the middle of the line.
- `waypoints`: bends, a flat list `[x1, y1, x2, y2, …]` of board points the line passes through in order (up to
  50). A straight line becomes a polyline, an elbow keeps right angles through them, a curve passes smoothly
  through them. They stay put when the end items move. In `update_items`, `[]` removes them, and a new `routing`
  drops them unless the same change sends new ones.
- Line: `stroke` (a color, gray by default), `strokeWidth` (`s`, `m`, `l`), `dash` (`solid`, `dashed`,
  `dotted`), `startArrow` and `endArrow` (`none`, `arrow`, `triangle`, `circle`, `diamond`, and those of the
  shape libraries below; by default no start arrow and a `triangle` at the end).

To draw shapes and the arrows between them in one call, give the shapes a `key` and name it in the ends:

```json
[
  { "type": "shape", "x": 0, "y": 0, "text": "Start", "key": "start" },
  { "type": "shape", "shape": "basic.diamond", "x": 300, "y": 0, "text": "Ok?", "key": "check" },
  { "type": "connector", "from": { "item": "start" }, "to": { "item": "check" }, "routing": "elbow" }
]
```

Deleting an item also deletes the connectors attached to it; `whiteboards_delete_items` returns every id removed.

## Mind maps and trees

Stickies, shapes and text items can form a tree; the board draws the lines between nodes and lays the tree out
after every change, so you never place nodes or draw connectors for it.

- A node names its parent in `treeParent` (a `key` from the same call or an id). It needs no `x` or `y`: it takes
  the parent's shape, size and style (`mindmap.root` gives `mindmap.topic`, which gives `mindmap.subtopic`), and in
  a mind map each child of the root gets its own branch color, kept by the nodes below.
- The root's `treeLayout`: `right` (mind map, the default), `both` (mind map on both sides) or `down` (org chart,
  the default for `org.*` shapes). Set it on the root only.
- Siblings keep their order top to bottom (left to right for `down`): the order you add them in.
- `collapsed: true` hides a node's subtree; `false` shows it again.
- In `update_items`, a new `treeParent` moves a node (with its subtree) under another; `""` takes it out of its tree,
  where you can place it with `x` and `y`. Deleting a node deletes its subtree.

```json
[
  { "type": "shape", "shape": "mindmap.root", "x": 0, "y": 0, "text": "Launch", "key": "root", "treeLayout": "both" },
  { "type": "shape", "text": "Marketing", "treeParent": "root", "key": "mkt" },
  { "type": "shape", "text": "Engineering", "treeParent": "root" },
  { "type": "shape", "text": "Blog post", "treeParent": "mkt" }
]
```

## Frames and groups

A **frame** is a titled box drawn under everything else (`type: "frame"`, 800x600 by default, `title`, `fill`
a color or `none`, never rotated). A **group** holds items so they move and delete as one (`type: "group"`, no
`x`, `y`, `w` or `h`: its members make it). An item is in a frame or group by its `parent`: the frame's or group's
id, or a `key` of the same call. Positions stay board coordinates: put an item inside a frame's box to have it look
inside.

```json
[
  { "type": "frame", "x": 0, "y": 0, "w": 760, "h": 300, "title": "This week", "key": "week" },
  { "type": "sticky", "x": 40, "y": 60, "text": "Mon", "parent": "week" },
  { "type": "sticky", "x": 280, "y": 60, "text": "Tue", "parent": "week" },
  { "type": "sticky", "x": 520, "y": 60, "text": "Wed", "parent": "week" }
]
```

- Group items already on the board: add `{ "type": "group", "members": ["<id>", "<id>"] }`. New items join a group
  of the same call by `parent: "<key>"`. A group needs at least one member. In `whiteboards_update_items`, `parent`
  moves an item into a frame or group, and an empty `parent` takes it out.
- Moving a frame (`x`, `y` in `whiteboards_update_items`) moves what it holds.
- A frame's `order` (a number) is its place in present mode and in a PDF export: lowest first. Frames without
  one present by position, top to bottom, then left to right.
- Deleting a frame or group deletes what it holds, and their connectors.
- A frame has no parent; a connector's parent can only be a group.

`whiteboards_align_items` lines items up by their boxes (`left`, `center`, `right`, `top`, `middle`, `bottom`) or
spaces them evenly (`distribute-horizontally`, `distribute-vertically`, three or more; the first and last stay).

## Shape libraries

`whiteboards_list_shape_libraries` lists every shape with its default size, colors and sections. Leave `w` and `h`
out and a shape takes its own size; give them to make it bigger.

| Library | Shapes |
|---|---|
| `flowchart` | `process`, `decision`, `terminator`, `data`, `document`, `multi-document`, `predefined`, `manual-input`, `manual-operation`, `preparation`, `database`, `delay`, `display`, `merge`, `connector`, `off-page`, `annotation` |
| `org` | `person` (sections: `role`), `team`, `vacancy` (sections: `role`) |
| `mindmap` | `root`, `topic`, `subtopic` |
| `bpmn` | `task`, `subprocess`, `start-event`, `intermediate-event`, `end-event`, `gateway-exclusive`, `gateway-parallel`, `gateway-inclusive`, `gateway-event`, `data-object`, `data-store`, `annotation`, `group` |
| `uml` | `class` (sections: `attributes`, `methods`), `interface` (`methods`), `enum` (`values`), `note`, `package`, `component`, `actor`, `use-case`, `state`, `initial`, `final`, `bar`, `object` |
| `er` | `entity` (sections: `attributes`), `weak-entity`, `relationship`, `attribute`, `key-attribute` |
| `dfd` | Yourdon: `process`, `entity`, `store`; Gane-Sarson: `gs-process`, `gs-entity`, `gs-store` |
| `vsm` | `process` (sections: `data`), `inventory`, `factory`, `truck`, `supermarket`, `kaizen`, `operator`, `timeline` |
| `ai` | `agent`, `model`, `memory`, `prompt`, `tool`, `vector-store` |

**Sections.** A shape with sections keeps its name or title in `text` and its other parts in `sections`, each text
like `text` (a string, a line per paragraph, or blocks). In `update_items` a section left out stays, and an empty
one is removed.

```json
{ "type": "shape", "shape": "uml.class", "x": 0, "y": 0, "text": "Order", "key": "order",
  "sections": { "attributes": "- id: Guid
- total: decimal", "methods": "+ pay()" } }
```

BPMN events and gateways, the UML actor and data objects show their text under the shape; keep it short.

**Connector ends** per kind of diagram:

| Diagram | Ends |
|---|---|
| UML | inheritance and realization `triangle-open` at the parent (realization with `dash: dashed`); composition `diamond` and aggregation `diamond-open` at the whole; dependency `arrow` with `dash: dashed` |
| ER (crow's foot) | at each end, how many of that entity: `er-one`, `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` |
| BPMN | sequence flow: the default `triangle`; message flow: `dash: dashed`, `startArrow: circle-open`, `endArrow: triangle-open`; association: `dash: dotted`, `endArrow: none` |
| Org chart, mind map | `endArrow: none`; `routing: elbow` for org charts, `curved` for mind maps |

**Swimlanes** (BPMN pools and cross-functional flowcharts) are their own type, `swimlane`: a titled pool (1200 ×
600 by default) split into lanes, with `title`, `direction` (`horizontal`: lanes are rows, titled on the left;
`vertical`: columns, titled on top), `lanes` (`[{ "title": "Customer", "size": 1 }, …]`, sizes relative to each
other) and `fill`. Items join it with `parent` (its id or key); which lane they are in is where they sit, so place
them inside the lane's band, past the titles (about 90 units from the pool's left edge, or its top when vertical).
Moving the pool moves what it holds; deleting it deletes it. Its parent can only be a frame; a frame's can be
nothing. In `update_items`, `lanes` replaces them all.

```json
[
  { "type": "swimlane", "x": 0, "y": 0, "w": 1200, "h": 400, "title": "Order", "key": "pool",
    "lanes": [{ "title": "Customer" }, { "title": "Shop" }] },
  { "type": "shape", "shape": "bpmn.start-event", "x": 120, "y": 75, "parent": "pool", "key": "s" },
  { "type": "shape", "shape": "bpmn.task", "x": 240, "y": 55, "text": "Order", "parent": "pool", "key": "t" },
  { "type": "connector", "from": { "item": "s" }, "to": { "item": "t" } }
]
```

## Images and pen

An image is uploaded first, over REST (MCP does not carry files), with the same API key the MCP connection uses:

```sh
curl -X POST "$PANDORA_URL/api/v1.0/whiteboards/images"   -H "X-Api-Key: $PANDORA_API_KEY"   -F "file=@diagram.png" -F "boardId=<board id>"
```

It answers `{ "id", "name", "width", "height" }` (PNG, JPEG, GIF or WebP, at most 20 MB). Then put it on a board:

```json
[{ "type": "image", "image": "<id>", "x": 0, "y": 0 }]
```

`w` and `h` default to the image's size fit within 800; give one of them and the other keeps the proportions. An
image belongs to the user, so any of their boards can show the same id. `whiteboards_get_board` lists an image with
its `name`.

A pen stroke is `{ "type": "pen", "x", "y", "w", "h", "points": [x0, y0, x1, y1, ...], "stroke": "blue",
"strokeWidth": "m" }`: the points are fractions of the box, from 0 to 1, so resizing the box scales the stroke.
`whiteboards_get_board` shows how many points a stroke has, not the points.

## Board settings

`whiteboards_update_board_settings` sets the board's `background` (a color, or `none` to follow the app's theme)
and its initial `view`, `{ "x", "y", "w", "h" }`: the area fitted on the screen when the board opens (otherwise
the whole board). `clearView: true` removes it. `lineJumps: true` draws a small arc where a connector crosses one
below it (`false` turns it off). `whiteboards_get_board` returns them in `board`.

## Links and layers

An item (not a group or connector) may carry a `link`: a URL (`https://`, `http://`, `mailto:`) or `item:<id>`,
which takes the reader to that item on the same board. In `whiteboards_add_items`, `item:<key>` names an item added
in the same call. `""` removes a link in `whiteboards_update_items`.

Layers are named sets of items that the user hides or locks together; they do not change what is drawn on top.
Set the whole list with `whiteboards_update_board_settings` `layers`: `[{ "id": "base" }, { "id": "notes",
"name": "Notes" }]` (the base layer needs no name; `hidden` and `locked` are booleans). Put an item on one with
`layer: "notes"` (`""` moves it back to the base). Items on a hidden layer are still listed by `whiteboards_get_board`.

## Structured items

Three item types hold more than a line of text:

- `code`: a code block. `code` is the source (plain text), `language` one of plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown, php, python, ruby, rust, sql, swift, typescript, yaml; `lineNumbers: true` shows
  them, `codeTheme: "dark"` keeps it dark on a light board. Width 480 by default; the height follows the lines.
- `grid`: a table. `cells` is a list of rows; a cell is a string, rich text or `{ "text": …, "fill": "blue" }`, and
  short rows are filled. `title` above it, `header: false` drops the tinted first row, `columns` gives relative widths.
  At most 50 rows by 20 columns. To change one cell, send the whole `cells` back.
- `card`: a flip card. `text` is the front, `back` the back, `flipped: true` shows the back, `backFill` its color.

```json
[
  { "type": "code", "x": 0, "y": 0, "language": "sql", "code": "SELECT id, name\nFROM users;" },
  { "type": "grid", "x": 600, "y": 0, "title": "Plan", "cells": [["Step", "Owner"], ["Build", "Ana"]] },
  { "type": "card", "x": 0, "y": 300, "text": "What is a monad?", "back": "A monoid in the category of endofunctors" }
]
```

`whiteboards_get_board` gives them back with the same fields and a plain text: a grid's cells joined with ` | `, a
card's back after `back: `.

## Versions

Every board keeps earlier states of its document. Before each change made through these tools the board is kept as it
was (source `agent`), unless a state was kept in the last minute; the web keeps one every 10 minutes of editing
(`edit`), a restore keeps the state it replaces (`restore`, with `restoredFrom`), and the user keeps named ones
(`named`). The 100 newest unnamed states stay, named ones always.

- `whiteboards_list_versions` lists them, newest first; `whiteboards_get_board` with `historyVersion` reads one.
- `whiteboards_restore_version` makes one the board again. To take back what you just did, restore the newest version
  with source `agent`; the state you replace is kept too, so the restore can be undone the same way.
- Tell the user before restoring: it replaces the whole board, including what they changed since.

## Pictures

`whiteboards_get_board_picture` shows how the board looks, as an image; with `frameId`, only that frame.
It is the last picture the web app took, a little after the user's edits, so:

- A board never opened in the web app has none: read it with `whiteboards_get_board` instead.
- What you just added is not in it until the user opens the board again. The text with the picture
  names the version it shows and says when the board has changed since.

Use it to check a layout the user drew; to check your own items, read them back.

## Icons and logos

An `icon` item is a general icon or a technology logo, square, with an optional label under it (`text`), and
connectors attach to it like to a shape. `icon` is `lucide:<name>` (Lucide's names: `lucide:server`,
`lucide:database`, `lucide:cloud`, `lucide:user`…) or `simple:<slug>` (Simple Icons' slugs, a curated set:
`simple:postgresql`, `simple:redis`, `simple:docker`, `simple:kubernetes`…). An unknown name fails with up to 5 close
ones; try one of them. Size: `w` (or `h`), 64 by default; both must be equal. A general icon takes `stroke` (default
`black`), a logo `fill` (its brand color by default; leave it out). Otherwise `fontSize`, `font`, `align` for the label.

```json
[
  { "type": "icon", "icon": "lucide:server", "x": 0, "y": 0, "text": "API", "key": "api" },
  { "type": "icon", "icon": "simple:postgresql", "x": 240, "y": 0, "text": "Database", "key": "db" },
  { "type": "connector", "from": { "item": "api" }, "to": { "item": "db" } }
]
```

## Templates

`whiteboards_list_templates` lists the built-in templates (`brainstorm`, `retrospective`, `kanban`,
`weekly-plan`, one per shape library: `flowchart`, `org-chart`, `mind-map`, `bpmn-process`, `uml-class`,
`er-diagram`, `cross-functional`, `data-flow`, and `venn`, `fishbone`, `t-chart`, `decision-tree`, `concept-map`,
`cloud-architecture`) and the user's own. A template is also a good example of a diagram's layout. `whiteboards_create_board` with `templateId` starts a
board as a copy of one; `whiteboards_save_as_template` keeps a board as a new template. A user's
template is a board: rename or delete it with the board tools.

## Laying out neatly

- Leave a gap of **40** between items. A row of stickies: `x = 0, 240, 480…`, same `y`.
- A grid of `n` columns: item `i` at `x = (i % n) * (w + 40)`, `y = floor(i / n) * (h + 40)`.
- A column of steps reads top to bottom: same `x`, `y` growing by `h + 40`.
- Group related items by color rather than by squeezing them together.
- Send everything in one `whiteboards_add_items` call when you can: one change, one undo for the user.

## Results

`whiteboards_add_items` returns the new ids in the order sent, and the document's version.
`whiteboards_get_board` lists every item, including types this guide does not cover (they come from
the web app); leave those alone unless the user asks.
