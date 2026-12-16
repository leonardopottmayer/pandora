[← Whiteboards](../README.md) · [Português](../pt-BR/api-reference.md)

# API reference

## REST

Under `/api/v1.0/whiteboards`, behind the `whiteboards` feature flag.

| Method | Route | What | Permission |
|---|---|---|---|
| GET | `/boards` | The user's boards (`archived` for the archived ones), each with its `folderId`. | `boards.read` |
| POST | `/boards` | Create a board, empty or from a template (`templateId` for the user's, `packTemplate` for a pack's), in `folderId` or at the root. | `boards.create` |
| GET | `/boards/{id}` | A board with its document and version. | `boards.read` |
| PUT | `/boards/{id}` | Rename. | `boards.update` |
| PUT | `/boards/{id}/folder` | Move into a folder, or to the root (`folderId` null). | `boards.update` |
| POST | `/boards/{id}/archive`, `/unarchive` | Archive, bring back. | `boards.update` |
| DELETE | `/boards/{id}` | Delete the board, its history and picture. | `boards.delete` |
| PUT | `/boards/{id}/content` | Save the document with the version read; a newer version answers a conflict. | `boards.update` |
| GET | `/boards/{id}/versions` | The history, newest first, 100 at a time. | `boards.read` |
| GET | `/boards/{id}/versions/{number}` | One version with its document. | `boards.read` |
| POST | `/boards/{id}/versions` | Keep the current state as a named version. | `boards.update` |
| PATCH | `/boards/{id}/versions/{number}` | Rename a version. | `boards.update` |
| POST | `/boards/{id}/versions/{number}/restore` | Restore a version (the current state is kept first). | `boards.update` |
| PUT | `/boards/{id}/picture` | Upload the board's picture (PNG up to 2048 px a side and 5 MB) and the area it covers. | `boards.update` |
| GET | `/boards/{id}/picture` | The last picture. | `boards.read` |
| POST | `/boards/{id}/save-as-template` | Save the board as a template. | `templates.create` |
| GET | `/templates` | The user's templates. | `templates.read` |
| GET | `/templates/packs` | The templates in the packs the user may use (`template` is `pack.key`, `category` the gallery's). | `templates.read` |
| PUT | `/templates/{id}` | Rename a template. | `templates.update` |
| DELETE | `/templates/{id}` | Delete a template. | `templates.delete` |
| POST | `/images` | Upload an image (up to 20 MB). | `boards.update` |
| GET | `/images/{id}`, `/images/{id}/preview` | An image, or its preview (the library thumbnail, at most 400 px a side). | `boards.read` |
| POST | `/images/from-library` | `{ libraryFileId, boardId? }`: an image already in the library, without a copy. | `boards.update` |
| GET | `/folders` | The user's folders, flat (`parentId` null at the root). | `boards.read` |
| POST | `/folders` | Create a folder (`name`, `parentId`). | `boards.create` |
| PUT | `/folders/{id}` | Rename. | `boards.update` |
| PUT | `/folders/{id}/parent` | Move into another folder or to the root (`parentId`); not into itself or one of its own. | `boards.update` |
| DELETE | `/folders/{id}` | Delete; its boards and folders move to its parent. | `boards.update` |
| GET | `/packs` | The packs the user may use. | `packs.read` |
| GET | `/packs/{id}/items` | A pack's shapes, icons and templates. | `packs.read` |
| POST | `/import` | Mermaid code or a draw.io file (`format`: `mermaid` or `drawio`, `source` up to 500 KB) as board items placed from (0, 0), with `warnings` for what was left out; changes no board. | `boards.update` |

## MCP tools

Agents read the guide topic `whiteboards` (`pandora_guide("whiteboards")`) before changing a board.

| Tool | What |
|---|---|
| `whiteboards_list_boards`, `_get_board` | The boards; one board with its whole document. |
| `whiteboards_create_board`, `_rename_board`, `_archive_board`, `_unarchive_board`, `_delete_board` | Board lifecycle; `create_board` takes a `folderId`. |
| `whiteboards_list_folders`, `_create_folder`, `_rename_folder`, `_move_folder`, `_delete_folder`, `_move_board` | Folders, and moving a board between them. |
| `whiteboards_add_items`, `_update_items`, `_delete_items` | Item edits in the document's format; the state before is kept as an `agent` version (at most one a minute). |
| `whiteboards_list_versions`, `_get_version`, `_save_version`, `_restore_version` | The history. |
| `whiteboards_get_board_picture` | The last picture, as an image; with `frame`, cut to that frame. |
| `whiteboards_add_library_image` | Makes an image already in the library available to a board; the answer is the image id to use in an `image` item. |
| `whiteboards_list_templates`, `_save_as_template`, `_rename_template`, `_delete_template` | Templates. |
| `whiteboards_list_pack_templates` | Pack templates; `whiteboards_create_board` takes one as `packTemplate`. |
| `whiteboards_list_packs`, `_list_pack_items` | Packs and their shapes and icons, to name them by key. |
| `whiteboards_import_diagram` | Mermaid (flowchart, sequence, class, ER) or draw.io drawn on a board at `x`, `y` (default: right of what is there), laid out automatically; an `agent` version like the item tools. |
