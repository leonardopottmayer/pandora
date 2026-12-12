# Whiteboards: organization

[Português](README.pt-BR.md)

**Status:** done (2026-12-12) on `feat/whiteboards-rebuild`.

Four small improvements asked after the Miro parity waves: folders for boards, a faster new-board dialog, categories in
its gallery and a shorter toolbar.

## Decisions (2026-12-12)

| # | Decision |
|---|---|
| D1 | **Folders with subfolders.** A board sits in at most one folder (none = the root). Deleting a folder moves what it holds (boards and subfolders) to its parent. Search looks in every folder. |
| D2 | **Thumbnails drawn on demand.** The dialog opens at once; a thumbnail is drawn when its card comes into view, one per frame, and kept in memory by template document and theme. |
| D3 | **Each template names its category** in the pack file (`category`), so one pack (Basic) can spread across categories. |
| D4 | **Toolbar: 8 fixed buttons and 5 groups** (13 in all, down from 23). A group's button opens its list, like "more shapes", and shows the icon of its last-used item. |

## Gallery categories

The dialog gets a column on the left: Blank, Your templates, then the categories. Search covers all of them.

| Key | Category | Templates from |
|---|---|---|
| `flows` | Flows and processes | Flowchart, BPMN, Value stream, Data flow |
| `software` | Software and data | UML, Entity relationship, Wireframe, Basic (software architecture, network diagram) |
| `cloud` | Cloud | AWS, Azure, Google Cloud, Kubernetes |
| `agile` | Agile and projects | Agile, Basic (Gantt chart, work breakdown structure) |
| `workshops` | Meetings and workshops | Meetings and retrospectives, Ideation |
| `research` | Research and design | Research and design, Mind map |
| `strategy` | Strategy and business | Strategy, Org chart, Basic (T-chart, logic model, Venn, fishbone, charts) |
| `presentations` | Presentations | Presentations |

## Toolbar

| Button | Holds |
|---|---|
| Fixed | Select, Sticky, Text, Shape, More shapes, Pen, Connector, Frame |
| Diagrams | Database table, Sequence, Swimlane, Code |
| Data and planning | Records, Chart, Grid, Card |
| Maps | Journey map, Story map |
| Documents and slides | Document, Slide |
| Media | Icons, Images, Stickers |

## Folders

- Table `wbd011_folder` (`id`, `user_id`, `parent_id` null for the root, `name` up to 100, `created_at`); a folder may
  not sit inside itself or its own subfolders. `wbd001_board.folder_id` (null = root). Deleting moves the content to the parent first; the foreign keys only set
  null as a guard.
- REST under `/api/v1.0/whiteboards/folders`: list (all of the user's, flat; the web builds the tree), create, rename,
  move (`PUT /folders/{id}/parent` `{ parentId }`), delete. `PUT /boards/{id}/folder` `{ folderId }` moves a board. `GET /boards` returns `folderId`.
- MCP: `whiteboards_list_folders`, `_create_folder`, `_rename_folder`, `_move_folder`, `_delete_folder`,
  `_move_board`; `whiteboards_create_board` takes `folderId`.
- Web: the current folder's path on top, then its folders and boards in the same list, folders first; boards and
  folders dragged onto a folder row or a part of the path, or moved with "Move to…" in the row menu; a new board goes
  into the open folder. Phones get the same list.
- First version (replaced the same day): a folder tree in a column left of the list, a dropdown on phones. The user
  found it ugly and awkward; the folders moved into the list, like a file manager's (option A of three).

## Steps

| # | Step |
|---|---|
| O1 | Thumbnails on demand and cached. |
| O2 | Categories in the pack files and the gallery's column. |
| O3 | The toolbar groups. |
| O4 | Folders: tables, API, MCP. |
| O5 | Folders on the list page. |
| O6 | Tests, docs, browser check. |

## Outcome

- **O1:** the dialog opens in 74 ms (longest task 69 ms), down from 1.54 s; only the thumbnails in view are drawn.
- **O2:** `wbd009_pack_item.category` (migration `20261218120011`), set in all 20 pack files (revisions raised);
  the gallery's column shows Your templates and the eight categories with their counts.
- **O3:** `BoardToolbar` with the groups above; the media group opens Icons (with the stickers tab) or an image.
- **O4–O5:** migrations `20261218120012` (`wbd011_folder`) and `20261218120013` (`wbd001.folder_id`); the `Folder`
  aggregate refuses a cycle; five folder endpoints and the board move; six MCP tools. On the list page the path is kept
  in `?folder=`, folders are rows of the list and move like boards, and a search result shows its folder path.
- **Checks:** 223 unit and 27 integration tests (Whiteboards and MCP), 235 web tests, tsc and eslint clean; checked in
  the browser: create folder, new board inside it, Move to… for a board and a folder (the folder itself left out of the
  picker), drop on a folder row and on the path, search across folders, delete a folder, the phone layout. A real mouse drag was not checked (the test browser does not start HTML drag from synthetic mouse
  events; the drop was checked with dispatched drag events).
