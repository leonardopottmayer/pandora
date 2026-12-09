# Whiteboards Q4 — frames, groups and arranging: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §4 (frames, groups), §5 (commands), §6,
§7 Q4. Builds on [Q1](q1-contract.md), [Q2](q2-contract.md) and [Q3](q3-contract.md) as built (see their "As built"
sections). Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and
client-web/DESIGN.md first.

**Done when:** a frame is drawn, titled, filled with items by dragging them in, and moved with its contents; a
selection is grouped, moved and deleted as one, and ungrouped; items are brought forward and sent backward one step;
a selection is aligned and distributed; dragging shows snapping guides to nearby items; copy, cut, paste and duplicate
work inside a board and between two boards (two tabs), connectors between copied items included; the tool and action
shortcuts work and are listed in the app; every action has undo; an agent adds a frame with items in it, groups
items and aligns them through MCP; engine and backend tests pass; the §6 budgets are met on the 5,000-item board
**with frames and groups** and the numbers are in the project README.

## Decisions (confirmed 2026-12-08)

| # | Question | Decided |
|---|---|---|
| D1 | Where membership is stored | **A `parent` field on the child** (`"parent": "<frame or group id>"`): one place per item, an item cannot end up in two frames, moving an item in or out patches only that item, and an MCP call can say `parent: "<key>"` like a connector's end (Q3 D4). |
| D2 | Position of an item inside a frame or group | **Board coordinates**, as now: drawing, hit-testing, connectors and MCP stay as they are; moving a frame moves each child (one `PatchItems`, small at the 200-item budget). |
| D3 | How an item joins or leaves a frame in the web | **Automatic on drop** (as Miro): an item whose center ends inside a frame after a move, a paste or its creation joins it; dragged out, it leaves. A highlighted frame shows where it will land. |
| D4 | Deleting a frame or a group | **Deletes its contents too** (and their connectors, as Q3 D3), in one undo step, in the web and through MCP; "ungroup" and dragging items out are how to keep them. |
| D5 | Clipboard | **The system clipboard, through the browser's copy, cut and paste events**, with the items as JSON under a type of our own plus their plain text: paste works between boards, tabs and windows, and copied items paste as text elsewhere; plain text pasted from outside becomes a sticky note. |

## Scope of Q4

- **Frames** (`type: "frame"`, `engine/items/frame/`): a rectangle with a `title` (plain text, at most 200 characters,
  default "Frame N") drawn above its top-left corner, and a `fill` (palette, default `white`; `none` allowed). No
  rotation. Frames are always drawn below every other item, whatever their `z`, and do not nest (a frame has no
  parent). Its contents are not clipped to it. It is selected by its title or its border; pressing inside its empty
  area starts a marquee, as on the board. Moving it moves its contents (and free connector ends among them);
  resizing it does not resize them, and items left outside it leave it. Double-click on the title edits it.
- **Groups** (`type: "group"`): no position of its own, like a connector (Q3 D1): its box is the box of its members.
  Ctrl+G groups the selection (at least two items; a group may hold groups and connectors); Ctrl+Shift+G ungroups.
  Clicking a member selects its outermost group; double-click selects the member inside it. A group moves, is
  restyled (its members' common styles), copied, ordered and deleted as one. A group whose members are all gone is
  removed with them. Resizing and rotating a group are out of Q4 (as for multi-selections today).
- **Order**: bring forward and send backward one step (above or below the next overlapping item), beside the existing
  front and back. A group is ordered as one block.
- **Align and distribute** (two or more items, from the style panel): left, center, right, top, middle, bottom;
  distribute horizontally and vertically (equal gaps, three or more items). On rotated items they use the item's
  bounding box.
- **Snapping guides** while moving and resizing: to the edges and centers of the items in view and to equal gaps
  between neighbours, within 6 screen pixels, shown as thin lines on the overlay. Alt held while dragging turns them
  off. No grid snapping.
- **Copy, cut, paste, duplicate**: copying takes the selection with its members (a frame's contents, a group's
  members) and the connectors whose both ends are copied; a copied connector with one end on an item left behind
  keeps that end as a free point where it was. Pasting gives new ids and places the copy at the pointer when it is over
  the board, else 20 units right and down of the original. Ctrl+D duplicates in place + 20. Alt+drag duplicates and
  moves the copy.
- **Shortcuts**: V select, N sticky, R rectangle, O ellipse, D diamond, C connector, F frame; Ctrl+C, Ctrl+X, Ctrl+V,
  Ctrl+D; Ctrl+G, Ctrl+Shift+G; Ctrl+] and Ctrl+[ forward and backward, with Shift for front and back; `?` opens the
  list of shortcuts. Shortcuts never fire while a text is being edited.
- Out of Q4: frames as slides and their order (Q6), frame presets (16:9, A4…), clipping a frame's contents, nesting
  frames, resizing or rotating groups and multi-selections, grid snapping, locking items, pasting images (Q5).

## Board document

Stays **format version 1**; Q1-Q3 boards are valid Q4 boards. With D1-A:

```json
{ "id": "f1…", "type": "frame", "x": 0, "y": 0, "w": 800, "h": 600, "rotation": 0, "z": 1,
  "title": "Ideas", "style": { "fill": "white" } }
{ "id": "g1…", "type": "group", "z": 9, "parent": "f1…" }
{ "id": "s1…", "type": "sticky", "x": 40, "y": 60, "w": 200, "h": 200, "rotation": 0, "z": 10,
  "parent": "g1…", "text": [/* rich text */] }
```

- `parent` names a frame or a group of the same document. A frame has no `parent`. A connector's `parent` can only be
  a group (it follows its ends, not a frame). No cycles.
- A `group` has `id`, `type`, `z` and optionally `parent`, but no `x`, `y`, `w`, `h` or `rotation`, and at least one
  member.

## Backend

- `BoardDocument.Check`: frames need the box fields, `rotation` 0, `title` a string of at most 200 characters and
  `style.fill` a color or `none`; groups skip the box fields; `parent` must name a frame or group of the document,
  a frame takes none, a connector's only a group, no cycles, every group has a member. A failure is 422
  `Whiteboards.InvalidDocument` naming the item.
- `BoardItems` (Domain/Documents): `Add` takes frames and groups, and `parent` by id or by a `key` of the same call
  (Q3 D4); `Update` changes `parent` (null leaves), a frame's `title` and `fill`, and moving a frame by `x`/`y` moves
  its contents by the same amount; `Delete` deletes a frame's or group's contents and their connectors too (D4) and
  returns every id; a new `Align` lines up or distributes a list of items by their boxes.
- MCP: `whiteboards_add_items` and `whiteboards_update_items` take frames (`type: "frame"`, `title`, `fill`) and
  groups (`type: "group"`), and `parent` on any item; `whiteboards_delete_items` says what it also removes;
  `whiteboards_get_board` shows `parent`, a frame's title, and a group without a box. One new tool,
  `whiteboards_align_items` (board, item ids, `left` / `center` / `right` / `top` / `middle` / `bottom` /
  `distribute-horizontally` / `distribute-vertically`).
- Guide topic `whiteboards`: a "Frames and groups" section (a frame with three stickies in it in one call with keys;
  grouping existing items; deleting a frame deletes its contents) and the align tool.

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `registry.ts` | `ItemTypeDefinition` gains optional `container` (`'frame'` or `'group'`: may hold members), `layer` (`'below'`: drawn before every other item) and `selectBy?(item, p, tolerance)` (where a press selects it: a frame's title and border). |
| `store.ts` | Keeps who holds whom (parent id → member ids), beside Q3's connector links; a group is placed from its members (Q3's `place` seam), so changing a member re-places its groups. Helpers: members (deep), outermost group, the frame at a point. |
| `items/frame/` | The definition: box, title (plain text, drawn at a fixed screen size), fill, border; title editing reuses a plain input over the title. |
| `items/group/` | The definition: placed from its members, draws nothing but its selection box. |
| `commands.ts` | Nothing new: grouping, joining a frame, copy and paste are `AddItems` / `PatchItems` / `RemoveItems` in one `Batch`. |
| `tools/arrange.ts` | Pure functions: align, distribute, one-step order, snapping (candidates from the spatial index in view, the nearest within tolerance per axis, the guide lines). |
| `clipboard.ts` | Pure: what a selection copies (members, connectors, free ends), its JSON and plain text, and the new items for a paste (new ids, offset, links remapped). |
| `Engine.ts` | Frame tool; selecting through groups and frames; moving a frame with its contents; joining and leaving frames on drop (D3); group, ungroup, order, align, distribute; snapping while moving and resizing; copy, cut, paste and duplicate through the host's clipboard events; the shortcuts. |
| `renderer.ts` | Frames first; snapping guides and the target frame on the overlay. While dragging a frame, its contents move to the top layer with it, as Q3 does for connectors. |

### Web (`components/`, `pages/`)

- Toolbar: the frame tool, and tooltips with each tool's shortcut.
- Style panel: a frame's fill; for two or more items an align menu (six alignments, two distributions); one-step
  forward and backward beside front and back; group and ungroup.
- A shortcuts dialog (`?` and a toolbar button), from one list the engine also uses.
- The page listens for `copy`, `cut` and `paste` on the board and hands them to the engine.
- i18n en and pt-BR for the new labels.

### Board generator

`generateBoard` puts the items in frames of about 50 and groups a tenth of them in pairs, so the budgets measure
frames and groups.

## Tests

- Backend unit: frame and group checks (box, title, fill, parent rules, cycles, empty group), `parent` by key, moving a
  frame moves its contents, deleting a frame deletes its contents and their connectors, align and distribute.
- Backend integration: one MCP call adds a frame with three stickies in it by key; `align_items` lines them up;
  deleting the frame removes them.
- Engine (Vitest): group placement follows its members; selecting through groups; joining and leaving a frame on drop;
  moving a frame moves its contents and free connector ends; align, distribute and one-step order; snapping finds the
  nearest edge or center and nothing beyond the tolerance; copy keeps members and inner connectors, frees ends left
  behind, and paste remaps ids; delete + undo brings a frame's contents back.

## Budgets (spec §6)

As Q1-Q3, on `?bench=5000` with connectors, frames and groups: pan, zoom, drag one and many items (with snapping on),
drag a frame of 50 items, resize at 60 fps; opening under 1 s. Numbers go to the project README under Measurements.

## Docs in Q4

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): frames, groups, the new MCP tool and the clipboard in the quick facts.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets; the
user reviews before the commit.

## As built (2026-12-08)

- `registry.ts`: instead of `layer` and `selectBy`, `below` (drawn first) and `fixedRotation`; a frame's `hitTest`
  takes only its border, and the engine looks for a frame title above a press. A new `relink` seam lets a type
  re-point its links when copied (a connector's ends).
- Copying takes the connectors attached to any copied item, not only those with both ends copied: an end on an item
  left behind becomes a free point where it was.
- Snapping is to edges and centers while moving; equal-gap snapping and snapping while resizing were left out.
- Creating a frame takes in the free items whose center is inside it. Resizing a frame lets out the members whose
  center ends outside; it takes nothing in.
- The engine listens for `copy`, `cut` and `paste` on its own container (the page does not wire them). The title of a
  frame is edited in a small input the page puts over it (`onEditTitle`, `titleFrame`).
- Alt while dragging both copies and turns snapping off.
