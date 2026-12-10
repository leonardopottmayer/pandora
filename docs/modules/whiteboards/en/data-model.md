[← Whiteboards](../README.md) · [Português](../pt-BR/data-model.md)

# Data model

Schema `whiteboards`, migrations in `migrations/migrations/whiteboards/` (and the member-role grant in
`admin/20261216120003-insert-adm003-member-whiteboards`).

| Table | What | Key columns |
|---|---|---|
| `wbd001_board` | A board or a template | `user_id`, `name` (≤ 100), `kind` (`board`/`template`), `item_count` (follows every save), `archived_at`, `created_at`, `updated_at`; the last picture: `picture_storage_backend`, `picture_storage_key`, `picture_version` (the document version it shows), `picture_taken_at`, `picture_x`/`_y`/`_w`/`_h` (the board area it covers, so a frame can be cut out of it) |
| `wbd002_board_content` | The board's document | PK `board_id` (cascade), `document` jsonb, `version` (≥ 1, +1 per save), `updated_at` |
| `wbd003_image` | An uploaded image, the user's | `user_id`, `board_id` (where it was uploaded, nullable), `name`, `content_type`, `size_bytes`, `width`/`height` (upright, after EXIF), `storage_backend`/`storage_key` (the original), `preview_storage_backend`/`preview_storage_key` (null when the original is its own preview) |
| `wbd004_file_blob` | Bytes of images, previews and pictures | `file_name`, `content_type`, `size_bytes`, `content` bytea; the row id is the storage key |
| `wbd005_board_version` | Earlier states of a board's document | `board_id` (cascade), `number` (per board, unique with it), `created_at`, `source` (`edit`, `agent`, `restore`, `named`), `restored_from` (on the state kept before a restore), `name` (≤ 80), `item_count`, `document` jsonb |

Image bytes are never deleted yet, so an earlier version still shows its pictures.

**History.** A version is a copy of `wbd002`'s document made by the database in the statement of the save that
replaces it, so a refused save keeps nothing and a save that changes nothing keeps nothing. When:

- a save from the web, when the newest version is 10 minutes old or more (or there is none);
- a change through the MCP tools, unless a version was kept in the last minute;
- a restore, always (`restored_from` names the version restored);
- "Save version", with a name.

After a version is kept, the unnamed versions past the 100 newest are deleted; named ones stay. Boards that existed
before W8 start with no versions.

## The document

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "shape", "shape": "flowchart.decision", "x": 0, "y": 0, "w": 160, "h": 110,
      "rotation": 0, "z": 3, "text": [ … ], "style": { "fill": "yellow", "align": "center" } },
    { "id": "…", "type": "connector", "from": { "item": "…", "anchor": "auto" }, "to": { "x": 400, "y": 80 },
      "routing": "elbow", "label": [ … ], "waypoints": [200, 160], "z": 4, "style": { "endArrow": "triangle" } }
  ],
  "board": { "background": "blue", "view": { "x": 0, "y": 0, "w": 1600, "h": 900 }, "lineJumps": true }
}
```

- `version` is the format version (1); a change to the format ships a migration in the web.
- Every item: `id` (a unique string), `type`, `x`, `y`, `w`, `h` (board units, w/h > 0), `rotation`
  (0 ≤ r < 360), `z` (integer), optional `parent`, and its type's fields: `shape` and `sections` (shape), `icon` (icon), `from`, `to`,
  `routing`, `label`, `waypoints` (connector), `locked` (any item but a group), `link` and `layer`, `title`, `order` (frame), `direction`, `lanes` (swimlane), `image`, `name` (image), `points` (pen), `treeParent`, `treeLayout`, `collapsed` (trees), `code`, `language` (code), `cells`, `columns`, `header` (grid), `back`, `flipped` (card), `text` and `style`. Connectors and groups
  have no box; groups have no `text` or `style`, and their members are the items that name them as `parent` (MCP
  takes `members` when it creates one).
- Rich text is an array of Notes blocks (see [Overview](overview.md#items)); a plain string is read as plain text.
- At most 50,000 items; the request carrying a whole document is capped at 16 MB.
- `style` checks: `fillOpacity` 0.1 to 1, `fontSize` s / m / l / xl / auto, `font` sans / serif / mono / hand,
  `valign` top / middle / bottom; a `text` item may have `fill` `none`.
- `waypoints` (connector): board coordinates `[x1, y1, x2, y2, …]`, an even count of 2 to 100 numbers.
- Icons: `icon` is `lucide:<name>` or `simple:<slug>`, `w` equal to `h`, and `style` only `stroke` (a general
  icon) or `fill` (a logo), `fontSize`, `font`, `align`. Adding or renaming one through the API refuses a name the set
  does not have and lists up to 5 close ones; a whole-document save checks only the form, so a name a later set drops
  is kept. The backend's list of names and brand colors is `Domain/IconSets/icons.json`, generated with the web's sets
  by `client-web/scripts/build-board-icons.mjs`.
- Links and layers: `link` is a URL (`https://`, `http://`, `mailto:`, at most 2,048 characters) or
  `item:<id>`, not on groups or connectors; `layer` names a layer in `board.layers`, absent for the base layer, not on
  groups. `board.layers` is `[{ id, name?, hidden?, locked? }]` with unique ids, at most 50, a name (at most 60
  characters) for every layer but `base`. Through the API an `item:` link must name an item on the board (or a `key`
  in the same call) and a layer must exist; a whole-document save checks only the form. Replacing the layers clears
  `layer` on items whose layer was dropped.
- Structured items: a `code` item has `code` (a string, at most 20,000 characters), `language` (plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown, php, python, ruby, rust, sql, swift, typescript, yaml) and
  `style` only `lineNumbers` (boolean) and `codeTheme` (`board` or `dark`). A `grid` has `title` (at most 200
  characters), `cells` (1 to 50 rows, all as long as `columns`; a cell is `{ text?, fill? }`), `columns` (1 to 20
  positive proportions), `header` (boolean) and `style` `fill`, `fillOpacity`, `fontSize`, `font`, `align`. A `card` has
  `text` (front), `back` (rich text), `flipped` (kept only when true) and `style.backFill`. Through the API a grid's cells
  may be strings, block lists or objects, and short rows are filled; heights are first guesses the web fits on load.
- Trees: `treeParent` (a sticky, shape or text item, itself one of those three; no cycles), `treeLayout` on a
  root only (`right`, `both`, `down`) and `collapsed` (a boolean, kept only when true). Branch lines are not items.
  The shape catalog's `child` names the shape a new node of that shape gets (`mindmap.root` → `mindmap.topic` →
  `mindmap.subtopic`).
- `board` is optional: `background` (a palette color or `#rrggbb`), `view` (`x`, `y`, `w` > 0, `h` > 0) and
  `lineJumps` (a boolean).
- Migration `20261216120013-update-wbd002-sticky-font-auto` set every sticky note's `fontSize` to `auto`.
- Unknown types and fields are kept as they are.
