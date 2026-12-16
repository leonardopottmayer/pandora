# Whiteboards

## The document

`whiteboards_get_board` returns the board's whole document; the item tools change it item by item in the
same format:

```json
{ "version": 1,
  "board": { "background": "white", "view": { "x": 0, "y": 0, "w": 1600, "h": 900 }, "lineJumps": false, "dialect": "postgresql" },
  "items": [
    { "id": "a1", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 1,
      "data": { "text": "Ideas", "style": { "fill": "yellow" } } } ] }
```

- **Coordinates** are board units (about pixels at 100% zoom), x to the right, y down. `rotation` in
  degrees, 0 up to 360. `z` stacks items: higher is on top.
- Every item has `id`, `type`, `z` and `data`; `parent` (the frame, slide or group it sits in) and `locked`
  (the user cannot move it by accident; agents are not blocked) are optional, and so is `link`: an
  `http`, `https` or `mailto` address, or `item:<id>` for another item (a mark on the item opens it), and `layer`: the id
  of one of `board.layers` (up to 20 `{ id, name, hidden?, locked? }`; a hidden layer's items are not drawn or exported,
  a locked layer's cannot be picked). Items with a box also
  have `x`, `y`, `w`, `h`, `rotation`. A type's own fields go in `data`; anything else is refused, and
  the error says what was wrong.
- **Trees** (mind maps, org charts): a sticky, shape or text can take `tree`: `{ "parent": "<node id>" }`
  on a node, `{ "layout": "right" | "both" | "down", "collapsed": true }` on the root (`collapsed` works
  on any node and hides its descendants). The board places every node from the root's position and
  draws the branch lines, so give only the root a place; no connectors are needed.
- **Colors**: white, gray, black, yellow, orange, red, pink, purple, blue, cyan, green, lime, or `#rrggbb`.
- **Text** (`data.text`, a connector's `data.label`): a plain string (a paragraph per line), or blocks:
  `[{ "type": "paragraph" | "bulleted" | "numbered" | "todo" | "heading" | "quote" | "divider", "content": [{ "text": "Hi", "marks": [{ "type": "bold" }] }], "children": [...] }]`.
  Marks: bold, italic, underline, strike, code, link (`attrs.href`), color and highlight (`attrs.color`).
  Only list items (bulleted, numbered, todo) take `children`, three levels at most. `props`: a heading needs
  `{ "level": 1 | 2 | 3 }`, a todo may take `{ "checked": true }`; a divider has no content.

## Item types

| type | box | data |
|---|---|---|
| `sticky` | yes, 200×200 usual | `text`; style `fill`, `fontSize` (s, m, l, xl, auto: shrinks to fit), `font` (sans, serif, mono, hand), `align` (left, center, right), `valign` (top, middle, bottom) |
| `shape` | yes | `shape` (pack key and item, as `basic.rectangle`, `flowchart.decision`, `uml.class`), `text`, `sections` (text by compartment, for shapes whose pack item lists `sections`: a UML class `{ "attributes": [...], "methods": [...] }`, an ER entity `attributes`, an org person `role`); style `fill`, `fillOpacity` (0.1 to 1), `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `fontSize`, `font`, `align`, `valign` |
| `text` | yes | `text`; style `fill` (or none), `fontSize`, `font`, `align` |
| `frame` | yes, never rotated, no parent | `title`, `order` (its place in a presentation); style `fill` (or none). Items join it with `parent`. |
| `group` | no | empty; its members (`parent` set to the group) make it, so it needs at least one. |
| `connector` | no | `from` and `to`: `{ "item": "<id>", "anchor": "auto" \| "top" \| "right" \| "bottom" \| "left" }` or a free point `{ "x", "y" }`; `routing` (straight, curved, elbow); `label`; `waypoints` (`[x1, y1, x2, y2, ...]`, up to 50 points); style `stroke`, `strokeWidth`, `dash`, `startArrow` and `endArrow` (none, arrow, triangle, circle, diamond, triangle-open, diamond-open, circle-open, er-one, er-zero-one, er-many, er-one-many, er-zero-many). Its parent can only be a group. |
| `icon` | yes, 64×64 usual | `icon` (pack key and item, as `lucide.cloud`, `simple-icons.github`, a cloud icon such as `aws.amazon-simple-storage-service`, `azure.app-services`, `gcp.bigquery`, `kubernetes.pod`, or a sticker `emoji.<code points>` as `emoji.1f600` or `emoji.2764-fe0f` (Twemoji); list a pack's items for the keys), `text` (a label under it); style `stroke` (a general icon's color), `fill` (a logo's color; cloud icons keep their own colors), `fontSize`, `font`, `align` |
| `image` | yes | `image` (a board image id from `whiteboards_add_library_image`, which takes a library file; a new file reaches the library through `files_create_upload_link`), `name` |
| `pen` | yes | `points`: `[x1, y1, x2, y2, ...]`, 2 to 5,000 points from 0 to 1 across the box; `highlight` (true draws it as a highlighter: wide, see-through); style `stroke`, `strokeWidth` |
| `code` | yes, its height follows its lines (30 + 20 per line + 12) | `code` (plain text, up to 20,000 characters), `language` (plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown, php, python, ruby, rust, sql, swift, typescript, yaml); style `lineNumbers` (true or false), `codeTheme` (auto: follows the board, dark) |
| `card` | yes, 240×160 usual | a flip card: `text` (front), `back`, `flipped` (true shows the back); style `fill`, `backFill`, `fillOpacity`, `fontSize` (or auto), `font`, `align`, `valign` |
| `grid` | yes; its height follows its rows (40 for the title + each row as tall as its tallest cell) | a table: `title` (optional), `columns` (1 to 20 widths, proportions), `cells` (1 to 50 rows, each with one cell per column; a cell is `{ text, fill }`, both optional), `header` (true tints the first row); style `fill`, `fillOpacity`, `fontSize`, `font`, `align` |
| `swimlane` | yes, never rotated; 1200×600 usual | a pool: `title`, `direction` (horizontal: lanes are rows; vertical: columns), `lanes` (1 to 20 `{ title, size }`, sizes relative to each other); style `fill`, `fillOpacity`. Holds items like a frame (their `parent` is the swimlane); a swimlane itself can only sit in a frame |
| `dbtable` | yes; its height follows its columns (34 for the header + 24 per column at fontSize m) | a database table: `name`, `schema`, `comment`, `columns` (each `{ "id", "name", "type", "pk", "nn", "uk", "identity", "default", "check", "comment" }`: `id` stable, short and unique in the table; `nn` is NOT NULL, a `pk` column always is; `type` free text as `varchar(120)`), `uniques` and `indexes` (`{ "id", "name"?, "columns": [column ids], "unique"? }`), `checks` (`{ "id", "name"?, "expression" }`); style `fill` (the header), `fontSize`, `font`. A column is a foreign key only through a reference (below). |
| `sequence` | yes, never rotated; its height follows its steps | a UML sequence diagram the board lays out: `participants` (1 to 20 `{ "id", "name", "kind" }`, kind `participant` or `actor`), `steps` in order (up to 200 `{ "id", "kind", "from", "to", "text" }`: kind `sync`, `async`, `reply` or `note`; a message goes `from` a participant `to` another or itself, a note sits over `from` or spans `from` to `to`; plain `text` up to 200), `fragments` (`{ "id", "kind", "label", "from", "to", "branches" }`: kind `alt`, `opt`, `loop` or `par`, `from` and `to` the first and last step it holds, `branches` `[{ "step", "label" }]` starting each further part); style `fill` (the participant boxes), `fontSize`, `font`. Activation bars are worked out: a `sync` message opens one on its target, the next `reply` from it closes it. Give it about 180 of width per participant. |
| `chart` | yes | a chart drawn from its own numbers: `kind` (`column`, `bar` horizontal, `line`, `area`, `pie`, `donut`), `categories` (1–50 names), `series` (1–10 of `{ id, name, values, color? }`, one number or `null` per category), optional `stacked` (column, bar, area), `title` (plain text), `legend` (default true), `labels` (default false), `style` (`fontSize`, `font`). A pie or donut draws the first series. |
| `records` | yes, its height follows its rows except in a matrix | records with typed fields shown in one `view` (`table`, `kanban`, `timeline`, `matrix`): `fields` (1–20 of `{ id, name, type, options? }`; the first is `text`, the record's name; types `text`, `number`, `select`, `tags`, `date`, `checkbox`; `options` 1–30 of `{ id, name, color? }` for select and tags), `records` (up to 500 of `{ id, values }`, `values` by field id: text, number, option id, list of option ids, `YYYY-MM-DD`, true/false), optional `kanban` `{ group }` (a select), `timeline` `{ start, end, group, scale: day/week/month }`, `matrix` `{ x, y, max, labels: [4 names] }` (numbers, 0 to `max`), `title`; style `fontSize`, `font` |
| `doc` | yes, its height follows its text; never rotated | a page of rich text (headings, to-dos, quotes, dividers, lists): `text`; style `fill`, `fontSize`, `font`, `align` |
| `slide` | yes, 960×540 (keeps 16:9), never rotated, no parent | a presentation slide that holds items like a frame: `title`, `notes` (speaker notes, up to 5,000), `order`; style `fill`. A board with slides presents its slides, not its frames. |
| `journey` | yes, its height follows its lanes; never rotated | a customer journey map: `title`, `stages` (1–20 `{ id, name }`), `lanes` (1–12 `{ id, name, kind: text \| emotion, color? }`), `cells` (lane id → stage id → text up to 500, text lanes only), `scores` (stage id → −2 to 2, drawn as a curve in emotion lanes); style `fill`, `fontSize`, `font` |
| `storymap` | yes, its height follows its cards; never rotated | a user story map: `title`, `activities` (1–30 `{ id, name, color? }`), `steps` (up to 100 `{ id, name, activity }`), `releases` (1–10 `{ id, name }`), `stories` (up to 500 `{ id, step, release, text }`, text up to 300; list order is the order in a cell); style `fill`, `fontSize`, `font` |

**Database models.** A relationship is a connector from the child table to the parent table with `reference`:
`{ "columns": [{ "from": "<child column id>", "to": "<parent column id>" }], "name"?, "onDelete"?, "onUpdate"? }`
(several pairs for a composite key; actions `no-action`, `restrict`, `cascade`, `set-null`, `set-default`). Do not set
its arrows or dash: the board works out the crow's feet (parent end one when the FK columns are NOT NULL, else zero or
one; child end one when they are unique, else many) and draws it solid when the FK columns are part of the child's PK,
dashed otherwise. Add the FK column to the child yourself, with the parent key's type. `board.dialect` (`postgresql`,
`mysql`, `sqlserver`, `oracle`, `sqlite`) picks the types the web suggests. Example:

```json
[{ "id": "cu", "type": "dbtable", "x": 0, "y": 0, "w": 260, "h": 82,
   "data": { "name": "customer", "columns": [{ "id": "id", "name": "id", "type": "bigint", "pk": true, "identity": true },
                                            { "id": "nm", "name": "name", "type": "varchar(120)", "nn": true }] } },
 { "id": "or", "type": "dbtable", "x": 400, "y": 0, "w": 260, "h": 82,
   "data": { "name": "order", "columns": [{ "id": "id", "name": "id", "type": "bigint", "pk": true, "identity": true },
                                         { "id": "cu", "name": "customer_id", "type": "bigint", "nn": true }] } },
 { "type": "connector", "data": { "from": { "item": "or" }, "to": { "item": "cu" }, "routing": "elbow",
   "reference": { "columns": [{ "from": "cu", "to": "id" }], "onDelete": "restrict" } } }]
```

Removing a column with `whiteboards_update_items` drops the reference pairs that named it, and a reference left with
none.
A board can also start from the `er` pack's ready model: `whiteboards_create_board` with
`packTemplate: "er.database-model"`. Every diagram type has one (`flowchart.flowchart`, `bpmn.order-process`,
`mindmap.mind-map`, `org.org-chart`, `uml.class-diagram`…): `whiteboards_list_pack_templates` lists them all.

Boards can sit in folders: `whiteboards_list_folders` gives the tree (`parentId`), `whiteboards_create_board` takes a
`folderId`, and `whiteboards_move_board` moves one. Deleting a folder moves what it holds to its parent.

`whiteboards_list_packs` and `whiteboards_list_pack_items` list the shapes a `shape` names and the icons an `icon` names, with each
one's usual size in its data: use it for `w` and `h`.

## Changing a board

- `whiteboards_add_items`: an array of items. `id` is made when left out (give your own to connect
  or nest items of the same call), `z` puts them on top, `rotation` is 0.
- `whiteboards_update_items`: an array of `{ id, ...fields }`. Fields sent replace the item's; `null`
  removes one (`"parent": null` takes it out of a frame). `data` and `data.style` merge key by key.
- `whiteboards_delete_items`: ids. Frames and groups take what they hold, a tree node its branch; connectors attached to
  anything removed go too, and so do groups left empty.
- `whiteboards_import_diagram`: Mermaid (`flowchart`/`graph`, `sequenceDiagram`, `classDiagram`, `erDiagram`) or a
  draw.io file's XML, laid out for you and added at `x`, `y` (default: right of what the board holds). Prefer it to
  placing many items by hand for flowcharts, sequence, class and ER diagrams; `warnings` lists what was left out.
- Before an agent's change the board's state is kept as a version with source `agent` (at most one a
  minute): `whiteboards_restore_version` takes changes back. A save from the web made at the same time
  wins; the tool retries once on the new state.

## Laying items out neatly

- Leave 40 to 80 units between items; line items up on the same x or y.
- Put a frame around a group of related items, with room (40 or more) inside its edges, and set each
  item's `parent` to it.
- Draw flows left to right or top to bottom, and connect items with `anchor: "auto"` unless a side matters.
- `whiteboards_get_board_picture` shows how the board looks, as the web app last drew it; pass `frame` (a frame's id)
  to see only that frame.
