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
| `shape` | 160 × 100 | `shape`, `text`, `fill` (white), `stroke` (gray) |

Shapes: `basic.rectangle` (default), `basic.rounded`, `basic.ellipse`, `basic.diamond`,
`basic.triangle`. More libraries come later; names are always `library.name`.

Both types also take `align`: `left`, `center` (default) or `right`.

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
- Line: `stroke` (a color, gray by default), `strokeWidth` (`s`, `m`, `l`), `dash` (`solid`, `dashed`,
  `dotted`), `startArrow` and `endArrow` (`none`, `arrow`, `triangle`, `circle`, `diamond`; by default no start
  arrow and a `triangle` at the end).

To draw shapes and the arrows between them in one call, give the shapes a `key` and name it in the ends:

```json
[
  { "type": "shape", "x": 0, "y": 0, "text": "Start", "key": "start" },
  { "type": "shape", "shape": "basic.diamond", "x": 300, "y": 0, "text": "Ok?", "key": "check" },
  { "type": "connector", "from": { "item": "start" }, "to": { "item": "check" }, "routing": "elbow" }
]
```

Deleting an item also deletes the connectors attached to it; `whiteboards_delete_items` returns every id removed.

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

## Pictures

`whiteboards_get_board_picture` shows how the board looks, as an image; with `frameId`, only that frame.
It is the last picture the web app took, a little after the user's edits, so:

- A board never opened in the web app has none: read it with `whiteboards_get_board` instead.
- What you just added is not in it until the user opens the board again. The text with the picture
  names the version it shows and says when the board has changed since.

Use it to check a layout the user drew; to check your own items, read them back.

## Templates

`whiteboards_list_templates` lists the built-in templates (`brainstorm`, `retrospective`, `kanban`,
`weekly-plan`, `flowchart`) and the user's own. `whiteboards_create_board` with `templateId` starts a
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
