[← Whiteboards](../README.md) · [Português](../pt-BR/overview.md)

# Overview

## Concepts

- **Board** — a name and one document. The list shows the user's boards, the last edited first, with a thumbnail
  (the last picture); archived boards are kept apart.
- **Folder** — boards can sit in folders, nested as deep as wanted; a board is in one folder or at the root. Deleting
  a folder moves its boards and folders to its parent; nothing else is deleted.
- **Document** — `{ "version": 1, "board": {…}, "items": [ … ] }`. `board` holds the board's own settings
  (`background`, `view`, `lineJumps`, `dialect`): the background color (`none` is plain, without dots), the view the
  board opens at, line jumps where connectors cross, and the database a model's column types are suggested for.
- **Item** — `{ id, type, z, parent?, locked?, tree?, link?, data }`, plus `x`, `y`, `w`, `h`, `rotation` for the types
  with a box. `z` orders items; frames are drawn under swimlanes, and swimlanes under everything else. A type's own
  fields go in `data`; a field the backend does not know is refused, with an error that says which.
- **Pack** — a set of shapes, icons and templates with a key (`basic`, `flowchart`, `lucide`…). Boards name pack
  content by key (`flowchart:decision`, `lucide:monitor`), so a pack change shows on every board. Twenty-two system packs
  ship in the code and are synced at startup, among them cloud icons (AWS, Azure, Google Cloud, Kubernetes) and
  wireframe controls.
- **Template** — a board document to start new boards from: saved by the user, or one that comes in a pack (93 ship
  with the system packs: one per diagram type, such as flowchart, BPMN, mind map, org chart, UML and database model,
  plus workshop boards in five template-only packs: meetings and retrospectives, ideation, research and design, agile,
  strategy; and screens and cloud architectures in the wireframe and cloud packs). Each pack template names a gallery
  category: flows, software, cloud, agile, workshops, research, strategy or presentations.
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
| `pen` | yes | no | `points`, `highlight`, `style` |
| `icon` | yes | no | `icon` (pack key), `text`, `style` |
| `code` | yes | no | `code`, `language`, `style` (`lineNumbers`, `codeTheme`) |
| `grid` | yes | no | `title`, `cells` (`text`, `fill`), `columns`, `header`, `style` |
| `card` | yes | no | `text` (front), `back`, `flipped`, `style` (`backFill`) |
| `dbtable` | yes, never turned | no | `name`, `schema`, `comment`, `columns` (`id`, `name`, `type`, `pk`, `nn`, `uk`, `identity`, `default`, `check`, `comment`), `uniques`, `indexes`, `checks`, `style` |
| `sequence` | yes, never turned | no | `participants` (`id`, `name`, `kind`: participant or actor), `steps` (`id`, `kind`: sync, async, reply or note; `from`, `to`, `text`), `fragments` (`id`, `kind`: alt, opt, loop or par; `label`, `from`, `to`, `branches` of `step` and `label`), `style` |
| `chart` | yes, never turned | no | `kind` (`column`, `bar`, `line`, `area`, `pie`, `donut`), `stacked`, `title`, `categories`, `series` (`id`, `name`, `values`, `color`), `legend`, `labels`, `style` |
| `records` | yes, never turned | no | `title`, `view` (`table`, `kanban`, `timeline`, `matrix`), `fields` (`id`, `name`, `type`: `text`, `number`, `select`, `tags`, `date`, `checkbox`; `options` for select and tags), `records` (`id`, `values` by field id), `kanban` (`group`), `timeline` (`start`, `end`, `group`, `scale`), `matrix` (`x`, `y`, `max`, `labels`), `style` |
| `doc` | yes, never turned | no | `text` (rich text with headings, to-dos, quotes and dividers), `style` |
| `slide` | yes, never turned, 16:9 | yes | `title`, `notes` (speaker notes), `order`, `style` |
| `journey` | yes, never turned | no | `title`, `stages` (`id`, `name`), `lanes` (`id`, `name`, `kind`: text or emotion, `color`), `cells` (lane → stage → text), `scores` (stage → −2 to 2), `style` |
| `storymap` | yes, never turned | no | `title`, `activities` (`id`, `name`, `color`), `steps` (`id`, `name`, `activity`), `releases` (`id`, `name`), `stories` (`id`, `step`, `release`, `text`), `style` |

**Sequence diagrams**: one `sequence` item holds the whole diagram. Participants spread evenly across its width and
its height follows the steps. A sync message opens an activation bar on its target and the next reply from that
participant closes it; a message to itself draws a loop. A note's `to` is optional (it spans `from` to `to`). A
fragment runs from one step to another, and each branch starts at a step inside it (an `alt`'s `else`). Names and
texts are edited on the board (Enter adds the next message); kinds, order and fragments in the side panel.

**Charts**: a `chart` item draws its own numbers: one value (or `null`, a gap) per category in each series. Columns
and bars are grouped or `stacked`, lines break at gaps, areas fill to zero; a pie or donut draws the first series, one
slice per category. The style bar switches the kind without losing the data; the side panel edits the numbers as a
grid and fills it from rows pasted from a spreadsheet. Series without a `color` take the palette in order.

**Records**: a `records` item is a small table of typed fields shown one of four ways, switched in the style bar
without losing anything. A table lists every record; a kanban puts a card per record in the column of its select
option (plus one for no value); a timeline draws a bar from the start date to the end date, a diamond when there is no
end, grouped by a select, on a day, week or month scale with a line for today; a 2×2 matrix places each record by two
number fields on axes from 0 to `max`, with a label per quadrant. With the item selected, a drag on the board moves a
card to another column, moves a bar or stretches its end by whole days, or places a point. The side panel edits the
view settings, fields, options and records, and replaces the records with rows pasted from a spreadsheet (the header
row names the fields; new columns become fields of a guessed type).

**Formats (W5)**: a `doc` is a page of rich text with headings, to-dos (a click on the box ticks it), quotes and
dividers. A `slide` is a 16:9 frame with speaker notes; a board with slides presents them instead of its frames, N
shows the notes while presenting, and the side panel orders the slides and edits their notes. A `journey` map has
stages across and lanes down: text lanes hold a note per stage (typed on the board), an emotion lane draws scores from
−2 to 2 as a curve whose points are dragged with the map selected. A `storymap` has activities, their steps and
release bands; a + in a cell adds a story and cards are dragged between cells. Both maps get their stages, lanes,
activities, steps and releases in the side panel. **Layers** (`board.layers`, an item's `layer`) hide or lock
whole sets of items; stacking stays by `z`. **Stickers** are Twemoji emoji as `emoji.<code>` icons, in the icons
panel's Stickers tab.

**Database models**: a connector between two `dbtable`s can carry `reference`: `columns` (pairs of a child column
and the parent column it refers to), `name`, `onDelete`, `onUpdate`. A column is a foreign key only through a
reference. The web draws the line from the FK column's row to the referenced column's row, with crow's feet and a
dash worked out from the columns (one or zero-one parent by NOT NULL, zero-one or many children by uniqueness, solid
when identifying). Drawing a connector from a table to another makes the reference, adding the FK columns to the
child when the drag did not start on one. Removing a column drops the pairs that named it, and a reference left with
none.

**Trees** (mind maps, org charts): a sticky, shape or text can take `tree`: `parent` names its parent node, the root
keeps `layout` (`right`, `both` or `down`) and `collapsed` hides a node's branch. The web places every node from the
root's position and draws the branch lines; deleting a node takes its branch, in the web and through MCP.

## Rules

- A save carries the version it read; a save over a newer version is refused, and the page offers a reload.
- Locked items do not move, resize or change, and are not deleted with others.
- Deleting a frame, swimlane or group takes what it holds; deleting an item takes the connectors attached to it;
  removing a table's column drops the reference pairs that named it.
- Images belong to the user: any of their boards can show one. Up to 20 MB; a WebP preview is made over 1024 px.

## Screens

- **Boards** (`/whiteboards`): the open folder's path on top, then its folders and boards in one list, folders first;
  the open folder is kept in `?folder=`. A click on a folder opens it; a click on a part of the path goes back up. A
  search looks in every folder and shows each result's path. New folder (inside the open one); a folder's or board's
  menu has rename, Move to… and delete; a board or folder dragged onto a folder row or a part of the path moves there. New board goes into the open folder: empty, from a pack's template or from one of the user's;
  the gallery has a search and a column with Your templates and the categories, and draws a thumbnail only when its
  card comes into view. Rename, archive, delete.
- **Board** (`/whiteboards/:id`): the canvas with the toolbar on the left (select, sticky, text, shape, more shapes,
  pen, connector, frame, and five groups that open a list and show their last-used tool: diagrams — database table,
  sequence, swimlane, code; data — records, chart, grid, card; maps — journey, story map; documents — doc, slide;
  media — icons and stickers, image), the style bar over the selection, and the top bar (undo,
  redo, present, find, history, zoom, export). Panels: shapes by pack, icons and logos, history with preview, and a
  database table's or reference's details (columns, keys, checks, indexes, the board's dialect; pairs and actions).
  Present mode walks the frames in order; export saves PNG, SVG or PDF. `?` lists the shortcuts. The more menu holds
  the board settings (background, line jumps, the view it opens at) and **Import diagram**: Mermaid code (flowchart,
  sequence, class, ER) or a .drawio file, laid out and dropped in the middle of the view as one undo step.
- **Drawing aids:** one selected sticky, shape or text shows a dot outside each side; a click adds a connected copy
  there (quick add), a drag draws a connector. Moving snaps to the edges and centers of the items in view, with red
  guides (Alt moves freely). Ctrl+Alt+C and Ctrl+Alt+V copy and paste a style. An item's link (an address, or a frame
  of the board) shows as a mark at its corner that opens it. The pen has four modes: pen, highlighter, eraser (whole
  strokes) and lasso (selects what it circles whole).
