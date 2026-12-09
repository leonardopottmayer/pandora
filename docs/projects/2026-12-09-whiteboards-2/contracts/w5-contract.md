# Whiteboards 2 W5 — big boards: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1–W4 and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** `Ctrl F` finds text anywhere on the board and steps through the matches; a link copied from an item
opens the board on that item, and an item linked to another item or frame takes the view there; items can be put on
layers that hide and lock together; the board can be read as a list in reading order, by keyboard and screen reader;
a board exported to a file comes back, images included, as a new board; agents set links and layers through MCP;
engine and backend tests pass; the budgets are met on the 5,000-item board and the numbers are in the project README.

## Decisions (confirmed 2026-12-09: A for all)

| # | Question | Options | Recommended |
|---|---|---|---|
| D1 | Find | **A** a find bar on the board (`Ctrl F`, the browser's own find is replaced on the board only): searches the plain text of every item (text, labels, frame and lane titles, connector labels, icon labels), case and accent blind; a count, `Enter` / `Shift+Enter` to step, the view moves to each match and it is outlined; all in the browser. **B** A plus replace. **C** the backend searches (a query parameter on the board), the web shows the results. | **A**: the whole document is already in the browser; replace is rare on a board and can come later. |
| D2 | Links to an item | **A** two things: "Copy link" on an item gives `/whiteboards/{id}?item={itemId}`, which opens the board on that item, selected; and a new optional field `link` on any placed item, a URL (`https`, `http`, `mailto`) or `item:{itemId}` on the same board; a small link mark at the item's top right, a click on it follows the link (an item: the view moves there, with a way back). **B** only the copied link; links between items go in text, as rich-text links to that URL (no new field). **C** A without the `link` field: text links to `?item=` on the same board move the view instead of opening a tab. | **A**: an icon, an image or a frame has no text to hold a link, and a diagram that jumps to its detail needs it. |
| D3 | Layers | **A** named sets, not stacking: `board.layers` (id, name, hidden, locked, in order) and `layer` on an item (none means the base layer); a hidden layer is not drawn, hit, exported or found; a locked layer acts as W1's lock for all its items; new items go to the active layer; the z order stays as it is. **B** stacking layers: each layer drawn above the one before, z order inside a layer. **C** no layers: hide and lock a selection (a `hidden` field per item), plus the list (D4) to find hidden items. | **A**: it hides and locks a set together, which is the need, without a second z order to explain and keep in step. |
| D4 | The board as a list | **A** a side panel "List": frames in presenting order (Q6) with their items inside, then the items outside frames, each group top to bottom then left to right; connectors as "A → B" under their source; a row selects the item and brings it into view; arrows, `Home`, `End` and `Enter` move and select; a tree with roles for screen readers; virtual scrolling. MCP unchanged: `_get_board` already gives agents every item with its parent. **B** A, and `_get_board` returns items in the same reading order (the order written twice, C# and TypeScript). **C** a flat list in z order. | **A**: agents read positions and parents fine; one implementation of the order. |
| D5 | Board backup | **A** "Export board" writes a `.board.json` file (format `pandora-board`, version, title, document, settings, and each image as base64 with its name and type); "Import board" on the list page creates a new board, uploads the images again, maps their new ids and saves the document; all in the web, through the existing endpoints. **B** A without images: an imported board on another account shows missing images. **C** a zip with the JSON and the image files. | **A**: one file that restores the whole board; no new endpoint. A board over 50 MB of images warns before export. |

## Scope of W5

- **Find** (D1): the find bar at the board's top right, a text box, the count ("3 of 12"), up, down, close. Items
  inside a collapsed node (W3) are found and their branch opens. Closing keeps the view where it is.
- **Links** (D2): the context menu and the style panel have "Copy link to item"; the board page reads `?item=`, fits
  the item in view and selects it (a missing item: the board opens as usual, a message says the item is gone). The
  style panel's "Link" field takes a URL or picks an item ("Link to item…": click the target on the board). The link
  mark is drawn at any zoom where the item is bigger than the mark; Ctrl+click and the mark both follow it. Following
  an item link keeps the view before it, `Backspace` or a "Back" chip returns. Deleting the target leaves the link,
  drawn broken (a struck mark), and following it says the item is gone. Present mode (Q6) follows item links too.
- **Layers** (D3): a "Layers" panel: add, rename, reorder, delete (its items go to the base layer), hide, lock, pick
  the active one; "Move to layer" on a selection. A hidden layer's items are left out of selection, `Ctrl+A`, find,
  the list (shown greyed, in a "hidden" group), the minimap, export and present mode; connectors to a hidden item
  are hidden with it. The base layer cannot be deleted or renamed but can be hidden and locked.
- **List** (D4): the "List" panel, toggled from the toolbar (`Ctrl+Shift+L`); each row shows the type's icon and the
  first line of text, or the type name; the selected item's row follows the board's selection.
- **Backup** (D5): "Export board" in the board's menu next to the SVG, PNG and PDF exports; "Import board" on the
  list page. A file with a newer format version or broken JSON is refused with a message; unknown item types are
  kept, as everywhere.
- Not in W5: replace, find across boards, stacking layers, layers per user, a link to a point on the board without
  an item, export or import of several boards at once.

## Board document

- Item: `link` (string, optional): `https:`, `http:` or `mailto:` URL, or `item:{id}`.
- Item: `layer` (string, optional): a layer id from `board.layers`; none or unknown means the base layer.
- `board.layers`: `[{ id, name, hidden?, locked? }]` in panel order; the base layer is `{ id: "base" }` and holds
  `hidden` and `locked` only.
- The backup file: `{ format: "pandora-board", version: 1, title, document, images: [{ id, name, type, data }] }`.

## Backend

- `BoardItems`: `link` checked on add and update (scheme allowed, `item:` naming an item of the board) and on
  whole-document saves (scheme only, a missing target is kept); `layer` kept as is.
- `BoardDocument` settings: `layers` checked (unique ids, names up to 60 characters, at most 50 layers, `base` kept).
- MCP: `_add_items` and `_update_items` take `link` and `layer`; `_get_board` returns them and `board.layers`;
  `_update_board_settings` takes `layers` (the whole list). Guide topic `whiteboards`: links, layers.
- No new endpoint: export and import use the board, content and image endpoints that exist.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `find.ts` (new) | Plain text of each item, the matches in reading order, the outline of the current one. |
| `order.ts` (new) | Reading order for the list and find: frames in presenting order, their items, the rest. |
| `layers.ts` (new) | Hidden and locked by layer; the store's queries leave hidden items out. |
| `renderer.ts` | The link mark, the find outline; hidden layers not drawn. |
| `Engine.ts` | Following links, the back stack, "link to item" picking, `?item=` focus. |
| `export/` | Hidden layers left out. |

### Web (`components/`, `pages/`)

- Find bar, Layers panel, List panel (antd `Tree` with `virtual`), the style panel's Link field, "Copy link to item".
- `BoardPage`: `?item=`; "Export board"; `WhiteboardsListPage`: "Import board".
- `services/`: the backup file (build, read, image re-upload and id mapping).
- i18n en and pt-BR.

## Tests

- Backend unit: `link` schemes allowed and refused, `item:` to a missing item refused on add and kept on a whole
  save; `layers` checks; MCP sets and reads `link` and `layer`.
- Integration: MCP adds an item with a link and a layer, sets the board's layers, reads them back.
- Engine (Vitest): find matches (case, accents, collapsed branches, hidden layers), reading order, hidden and locked
  layers (hit, selection, `Ctrl+A`, export), the link mark and following, the back stack.
- Web: the backup file round trip (export, import, image ids mapped).

## Budgets

On the 5,000-item board: find under 30 ms per keystroke; the list panel opens under 200 ms and scrolls at 60 fps; a
layer with half the items hidden and shown again, and pan and zoom with it hidden; export and import time of the
bench board's file and its size. Numbers in the project README.

## Docs in W5

- The module docs: overview (find, links, layers, list, backup), data model (`link`, `layer`, `board.layers`, the
  backup file), API reference (MCP fields), the guide topic.
- This project's README: W5 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `npm run lint`, `npm test` and
`npm run build` in client-web; the board checked in the browser (light and dark).

## Built differently

- **`order.ts` holds find and the reading order; the layers live in `store.ts`** (no `find.ts` or `layers.ts`): find
  is a walk over the reading order, and hiding has to reach every query the store answers.
- **The list has no shortcut:** Ctrl+Shift+L is already lock. It opens from the header button.
- **Back is a chip and Alt+←**, not Backspace, which deletes the selection.
- **"Copy link" sits in the link popover** of the style panel: the board has no context menu.
- **The list's keyboard is antd Tree's own** (arrows, Enter).
- **The layer list is saved without undo** (like the board's other settings); moving the items off a deleted layer
  is an undo step. Opening a collapsed branch for a find match is an undo step too.
- **New items never go to a hidden layer:** hiding the active layer makes the base active.
