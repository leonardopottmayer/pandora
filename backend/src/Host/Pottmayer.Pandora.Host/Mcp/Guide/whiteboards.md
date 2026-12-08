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
