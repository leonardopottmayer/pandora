[← Whiteboards](../README.md) · [Português](../pt-BR/overview.md)

# Overview

## Concepts

- **Board** — a name and one document. The list shows the user's boards, the last edited first, with a thumbnail
  (the last picture); archived boards are kept apart.
- **Document** — `{ "version": 1, "board": {…}, "items": [ … ] }`. `board` holds the board's own settings
  (`background`, `view`, `lineJumps`); the document accepts them, but the rebuilt web does not draw them yet.
- **Item** — `{ id, type, z, parent?, locked?, tree?, data }`, plus `x`, `y`, `w`, `h`, `rotation` for the types
  with a box. `z` orders items; frames are drawn under swimlanes, and swimlanes under everything else. A type's own
  fields go in `data`; a field the backend does not know is refused, with an error that says which.
- **Pack** — a set of shapes, icons and templates with a key (`basic`, `flowchart`, `lucide`…). Boards name pack
  content by key (`flowchart:decision`, `lucide:monitor`), so a pack change shows on every board. Twelve system packs
  ship in the code and are synced at startup.
- **Template** — a board document saved by the user to start new boards from.
- **History** — earlier states of the document, each with why it was kept: `edit` (the web saved after ten minutes
  without a kept version), `agent` (before an agent's change, at most one a minute), `restore` (before a restore) or
  `named` (kept by hand, with a name). The 100 newest unnamed versions are kept, named ones always. A preview opens a
  version read-only; restoring keeps the current state first.
- **Picture** — the last PNG the web took of the board, with the board area it covers and the document version it
  shows. It is the list's thumbnail and what agents look at (whole, or cut to one frame).

## Item types

| Type | Box | Holds items | `data` |
|---|---|---|---|
| `sticky` | yes | no | `text` (rich text), `style` |
| `text` | yes | no | `text`, `style`; a free text left empty goes away |
| `shape` | yes | no | `shape` (pack key), `text`, `sections` (text per compartment, as a UML class's `attributes` and `methods`), `style` |
| `connector` | no (placed from its ends) | no | `from`, `to` (an item and an anchor, or a point), `routing` (straight, elbow, curved), `label`, `waypoints`, `style` |
| `frame` | yes | yes | `title`, `order` (slide order), `style` |
| `group` | no (its members' box) | yes | — |
| `swimlane` | yes | yes | `title`, `direction` (rows or columns), `lanes` (`title`, `size`), `style` |
| `image` | yes | no | `image` (an uploaded image id), `name` |
| `pen` | yes | no | `points`, `style` |
| `icon` | yes | no | `icon` (pack key), `text`, `style` |
| `code` | yes | no | `code`, `language`, `style` (`lineNumbers`, `codeTheme`) |
| `grid` | yes | no | `title`, `cells` (`text`, `fill`), `columns`, `header`, `style` |
| `card` | yes | no | `text` (front), `back`, `flipped`, `style` (`backFill`) |

**Trees** (mind maps, org charts): a sticky, shape or text can take `tree`: `parent` names its parent node, the root
keeps `layout` (`right`, `both` or `down`) and `collapsed` hides a node's branch. The web places every node from the
root's position and draws the branch lines; deleting a node takes its branch, in the web and through MCP.

## Rules

- A save carries the version it read; a save over a newer version is refused, and the page offers a reload.
- Locked items do not move, resize or change, and are not deleted with others.
- Deleting a frame, swimlane or group takes what it holds; deleting an item takes the connectors attached to it.
- Images belong to the user: any of their boards can show one. Up to 20 MB; a WebP preview is made over 1024 px.

## Screens

- **Boards** (`/whiteboards`): the list with thumbnails, new board (empty or from a template), rename, archive,
  delete.
- **Board** (`/whiteboards/:id`): the canvas with the toolbar on the left (select, sticky, text, shapes, connector,
  frame, pen, code, card, grid, swimlane, icons, image), the style bar over the selection, and the top bar (undo,
  redo, present, find, history, zoom, export). Panels: shapes by pack, icons and logos, history with preview.
  Present mode walks the frames in order; export saves PNG, SVG or PDF. `?` lists the shortcuts.
