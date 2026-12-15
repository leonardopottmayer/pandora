[← Whiteboards](../README.md) · [Português](../pt-BR/data-model.md)

# Data model

Schema `whiteboards`, migrations in `migrations/migrations/whiteboards/`.

| Table | What |
|---|---|
| `wbd001_board` | A board: `user_id`, `name`, `folder_id` (null at the root), `item_count`, `archived_at`, `created_at`, `updated_at`. |
| `wbd002_board_content` | Its document (`document` jsonb) and `version`, one row per board. |
| `wbd003_board_picture` | The last picture: its file (`storage_backend`, `storage_key`), the `document_version` it shows and the board area it covers (`x`, `y`, `w`, `h`), `taken_at`. |
| `wbd004_user_template` | A template the user saved: `name` and `document`. |
| `wbd005_image` | An image boards show: `library_file_id`, the file in the user's library (name, size and the thumbnail used as preview come from there); `board_id` only records where it came from. The old file columns are no longer written. |
| `wbd006_file_blob` | The module's file storage: the bytes of board pictures (and, until a later migration drops them, of the images copied to the library). |
| `wbd007_board_version` | An earlier state: `number`, `source` (`edit`, `agent`, `restore`, `named`), `restored_from`, `name`, `item_count`, `document`. |
| `wbd008_pack` | A pack: `key`, `owner_user_id` (null for a system pack), `name`, `description`, `access` (`free`, `granted`), `revision`, `status` (`active`, `retired`). |
| `wbd009_pack_item` | A pack's item: `kind` (`shape`, `icon`, `template`), `key`, `name`, `tags`, `position`, `data` (jsonb), `category` (a template's gallery category: `flows`, `software`, `cloud`, `agile`, `workshops`, `research`, `strategy`, `presentations`). |
| `wbd010_pack_grant` | Who may use a granted pack: `source` (`admin`, `purchase`), `granted_at`, `expires_at`. No pack is granted today. |
| `wbd011_folder` | A folder of boards: `user_id`, `parent_id` (null at the root), `name`, `created_at`. |

## The document

```json
{
  "version": 1,
  "board": { "background": "none" },
  "items": [
    { "id": "a1b2c3d4e5f6", "type": "sticky", "z": 1, "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0,
      "data": { "text": [{ "type": "paragraph", "content": [{ "text": "Ideas" }] }], "style": { "fill": "yellow" } } },
    { "id": "f6e5d4c3b2a1", "type": "connector", "z": 2,
      "data": { "from": { "item": "a1b2c3d4e5f6", "anchor": "auto" }, "to": { "x": 400, "y": 100 } } }
  ]
}
```

- Ids are 12 letters and digits. `z` is unique enough to order; frames and swimlanes draw under other items.
- Common fields: `id`, `type`, `z`, `parent` (a frame, swimlane or group holding it), `locked`, `tree`, `link` (an
  `http`, `https` or `mailto` address, or `item:<id>`, up to 2,000 characters); `x`, `y`,
  `w`, `h`, `rotation` for the types with a box. Everything else goes in `data` (see the
  [item types](overview.md#item-types)); unknown fields are refused.
- A `dbtable`'s column `id`s are stable (1–40 letters, digits, `-`, `_`) so references survive renames; column names
  are unique in the table, case aside. `board.dialect` is `postgresql`, `mysql`, `sqlserver`, `oracle` or `sqlite`.
- A `sequence`'s participant, step and fragment `id`s follow the same rule. It has 1–20 participants, up to 200
  steps and 50 fragments; a step's `from` and `to` are its participants, a fragment's `from`, `to` and branch steps are
  its steps, in order.
- A `chart` has 1–50 categories and 1–10 series with unique `id`s; each series has exactly one value (a number or
  `null`) per category.
- A `records` item has 1–20 fields with unique `id`s, the first a text; select and tags fields have 1–30 options
  (others none); up to 500 records, each value matching its field (a date as `yyyy-MM-dd`, a select an option id,
  tags unique option ids, text up to 1,000 characters). The view settings name fields of the right type; the matrix
  `max` is above 0 and `labels` has four entries.
- `board.layers` has up to 20 `{ id, name, hidden?, locked? }` with unique ids; an item's `layer` names one of them.
- A `slide` holds items like a frame and has no parent; `notes` up to 5,000 characters. A swimlane sits in a frame or
  a slide.
- A `journey` has 1–20 stages and 1–12 lanes with unique ids; `cells` name text lanes and stages (text up to 500),
  `scores` name stages (−2 to 2). A `storymap` has 1–30 activities, up to 100 steps (each naming an activity), 1–10
  releases and up to 500 stories (each naming a step and a release; text up to 300).
- A pack template's item `data` is a whole board document, checked like a saved one when a board is made from it.
- Colors are palette names or `#rrggbb`. Rich text is a list of blocks (`paragraph`, `bulleted`, `numbered`, `todo`, `heading`, `quote`,
  `divider`; list types with sub-items in `children`, a heading with `props.level` 1–3, a to-do with `props.checked`) holding runs `{ text, marks? }`, a subset of Notes' block format checked by `RichText`.
