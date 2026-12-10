[← Whiteboards](../README.md) · [Português](../pt-BR/api-reference.md)

# API reference

## REST

Base `api/v1.0/whiteboards`. Everything is scoped to the user: another user's board or image answers 404. API keys
work, so an agent can upload an image with `curl`.

| Method | Route | Permission | What |
|---|---|---|---|
| GET | `boards?archived=` | boards.read | The user's boards (templates left out), as summaries with item count and dates |
| POST | `boards` | boards.create | Create (`name`, optional `templateId`: a built-in name or one of the user's templates) |
| GET | `boards/{id}` | boards.read | The board with its document (raw JSON) and version |
| PUT | `boards/{id}` | boards.update | Rename (`name`) |
| POST | `boards/{id}/archive`, `boards/{id}/unarchive` | boards.update | |
| PUT | `boards/{id}/content` | boards.update | Save the whole document: `{ document, version }`; 409 `Whiteboards.VersionConflict` when `version` is stale. Returns the new `{ version }`. At most 16 MB |
| POST | `boards/{id}/save-as-template` | templates.create | A template from the board (optional `name`) |
| PUT | `boards/{id}/picture` | boards.update | The board's picture: multipart `file` (PNG, ≤ 2,048 px, ≤ 5 MB), `version`, `x`, `y`, `w`, `h` |
| GET | `boards/{id}/picture` | boards.read | The picture's PNG |
| DELETE | `boards/{id}` | boards.delete | A board or one of the user's templates |
| GET | `boards/{id}/versions?before=` | boards.read | The board's history (W8), newest first, 100 at a time below `before`; no documents |
| GET | `boards/{id}/versions/{number}` | boards.read | One earlier state with its document |
| POST | `boards/{id}/versions` | boards.update | "Save version": the board as last saved, with a `name` (1 to 80 characters) |
| PATCH | `boards/{id}/versions/{number}` | boards.update | Name a version (`name`; empty clears it) |
| POST | `boards/{id}/versions/{number}/restore` | boards.update | Make it the board's document: `{ expectedVersion }`, 409 when stale; the state replaced is kept first. Returns the new `{ version }` |
| GET | `templates` | templates.read | Built-in templates (named by the UI language) and the user's |
| POST | `images` | boards.update | Upload: multipart `file` (PNG, JPEG, GIF or WebP, ≤ 20 MB) and optional `boardId`; 422 `Whiteboards.UnsupportedImage` for bytes that are not an image |
| GET | `images/{id}`, `images/{id}/preview` | boards.read | The original and the preview, cached as immutable |

Errors (`Whiteboards.` prefix): `NotFound`, `TemplateNotFound`, `ItemNotFound`, `ImageNotFound`, `NoPicture`,
`InvalidName`, `InvalidDocument`, `InvalidItem`, `InvalidPicture`, `VersionConflict`, `EmptyImage`, `ImageTooLarge`,
`UnsupportedImage`, `VersionNotFound`, `InvalidVersionName`.

## MCP tools

Under the `whiteboards` feature flag, with the same permissions. The guide topic `whiteboards` explains the items,
connectors, containers, shape libraries and icons with examples.

| Tool | What |
|---|---|
| `whiteboards_list_boards` | The boards, archived or not |
| `whiteboards_get_board` | A board's items as text: id, type, shape, box, plain text, style, parent, connector ends, link, layer, a code block's code and language, a grid's cells and a card's back and side; and `board.layers`. With `historyVersion`, an earlier state |
| `whiteboards_list_versions` | The board's history: number, time, source, `restoredFrom`, name, item count (W8) |
| `whiteboards_restore_version` | Make an earlier state the board again; the state replaced is kept, so it can be taken back |
| `whiteboards_get_board_picture` | The board's last picture, or a frame cut out of it, and whether the board changed since |
| `whiteboards_create_board` | Create, optionally from a template (`templateId`) |
| `whiteboards_rename_board`, `_archive_board`, `_unarchive_board`, `_delete_board` | |
| `whiteboards_list_templates`, `whiteboards_save_as_template` | |
| `whiteboards_list_shape_libraries` | The shape catalog: libraries, shapes, default sizes and sections |
| `whiteboards_add_items` | Add items; a `key` per item lets one call add shapes and the connectors between them. A `treeParent` (key or id) adds a tree node: no `x`/`y` needed, the shape, size, style and branch color come from the parent, and the tree is laid out. An `icon` (`lucide:<name>` or `simple:<slug>`) adds an icon or logo; an unknown name fails with up to 5 close ones. `code`, `grid` and `card` take `code`, `language`, `lineNumbers`, `codeTheme`, `title`, `cells`, `columns`, `header`, `back`, `flipped`, `backFill` |
| `whiteboards_update_items` | Change only the fields named, per item (including `locked`, a connector's `waypoints`, and `treeParent` (empty takes the node out), `treeLayout`, `collapsed`, an icon's `icon`, `link` and `layer` for any item, an empty string removes them, and the code, grid and card fields); trees are laid out after |
| `whiteboards_update_board_settings` | The board's background, initial view (`clearView` removes it), line jumps and `layers` (the whole list; an empty one removes it) |
| `whiteboards_align_items` | Align or distribute items |
| `whiteboards_delete_items` | Delete items, with their connectors and the contents of containers |
