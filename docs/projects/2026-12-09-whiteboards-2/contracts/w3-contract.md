# Whiteboards 2 W3 — mind maps and trees: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1–W2 and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** `Tab` on a selected shape adds a child to it and `Enter` while editing a node adds a sibling, both
opening the new node's text; the tree lays itself out (right, both sides, down) after every change; a branch
collapses behind a count and opens again; each branch of a mind map gets its own color; the same tree drawn down
makes an org chart or a work breakdown; dragging a node onto another moves it there, between siblings reorders it;
every action has undo; an agent builds a mind map in one `_add_items` call; engine and backend tests pass; the budgets
are met on the 5,000-item board and the numbers are in the project README.

## Decisions (confirmed 2026-12-09)

| # | Question | Options | Decided |
|---|---|---|---|
| D1 | How the tree is stored | **A** a field on the node: `treeParent` (the id of its parent node); the root has `treeLayout`; the engine draws the branch lines from that, no connector items. **B** branches are connector items marked `branch: true`; the tree is read from them. | **A**: half the items, a branch can't be deleted or attached wrong by hand, an agent writes one field. Ordinary connectors still link nodes for anything else. |
| D2 | Who places the nodes | **A** the layout, always: every change to a tree (add, delete, collapse, resize, text that grows a node, drop) lays it out again from its root's position. **B** free positions, with a "Tidy up" button that lays the tree out once. | **A**: what makes a mind map fast; nobody tidies by hand. Moving the root moves the tree. |
| D3 | Order of siblings | **A** by position: before laying out, siblings are sorted by where they are on the cross axis, so dropping a node between two siblings puts it there; a new child goes last. In `both`, the side a root child is on is the side it is dropped on; new ones go to the side with fewer nodes. **B** a stored `treeOrder` number per node. | **A**: no field to keep in step; drag is the reorder gesture. |
| D4 | Branch colors | **A** stored when a node is made: a child of the root gets the next color of the palette in `style.stroke` (the topic's border, the subtopic's line and the branch line); deeper children copy their parent's style. Changed later like any style. **B** worked out when drawing from the branch's place, not stored and not editable. | **A**: the user (and an agent) can recolor a branch; nothing hidden. |
| D5 | Deleting a node | **A** deletes its subtree (one undo step). **B** its children move up to its parent. | **A**: what every mind map tool does; B is a drag away. |
| D6 | Keys while editing a node's text | **A** `Tab` ends editing and adds a child, `Enter` ends editing and adds a sibling, `Shift+Enter` is a new line. **B** keys only on a selected node (not while editing): `Tab` child, `Enter` edits as today, `Shift+Enter` sibling. | **A**: typing a whole map without the mouse is the point. Outside a tree `Enter` stays a new line. |

## Scope of W3

- **Starting a tree**: `Tab` on any selected shape, sticky note or text item that is not in a tree, locked, a
  container or an image makes it a root (`treeLayout`: `down` for the org chart shapes, `right` for the rest) and adds
  its first child. The root's style panel picks the layout: `right` (mind map to one side), `both` (mind map to both
  sides) or `down` (org chart, work breakdown).
- **New nodes**: a child takes its parent's shape, size and style, except the catalog's `child` names the next one
  (`mindmap.root` → `mindmap.topic` → `mindmap.subtopic`); text empty, selected, in text editing (as W2's quick add).
  `Enter` on the root adds a child.
- **Layout**: a tidy tree; levels 80 board units apart across (`right`, `both`) or 60 down (`down`), siblings 20 apart;
  each subtree takes the room it needs, its parent centred on it. Branch lines: curved from the parent's outer side
  to the child's inner side for `right` and `both`, elbow (down, across, down) for `down`, in the child's
  `style.stroke` (gray when none), drawn below the nodes. Runs in the engine and, for MCP, the same in the backend
  (no text measuring: it uses the nodes' `w` and `h`).
- **Collapse**: `collapsed: true` on a node hides its descendants (not drawn, not hit, not exported, skipped by the
  layout); a small circle with the count of hidden nodes sits at its outer side and a click opens it; a node with
  children shows a "−" circle there on hover to collapse it. One undo step each.
- **Drag**: dragging a node moves its subtree with it; dropping it on another node of any tree makes it that node's
  last child (not into its own subtree); dropping it elsewhere reorders it among its siblings (D3) or, when it is
  dragged far from the tree (past 2 levels' room), takes it out as a root of its own. Dragging the root moves the
  tree. One undo step.
- **Delete** (D5): the subtree goes, and connectors attached to it as today.
- **Copy, duplicate**: a copied subtree keeps its shape (`treeParent` remapped inside the copy); a copied node whose
  parent is not copied becomes a root with its old tree's layout.
- Not in W3: arrow keys moving between nodes (they still nudge), radial layouts, left/up layouts, node width that
  follows its text.

## Board document

- Any box item: `treeParent` (an id of a box item on the board, no cycles), `treeLayout` (`right`, `both`, `down`; on
  a root only, i.e. no `treeParent`), `collapsed` (boolean, absent means open).
- Catalog `shapes.json`: optional `child` (the shape a new child takes).

## Backend

- `BoardItems`: the three fields checked on add, update and whole-document saves (parent exists and is a box item,
  no cycle, layout only on a root); deleting an item deletes its subtree; a frame or swimlane can't be a node.
- `BoardTrees` (Domain): the layout (same as the engine's), the child's shape and style (D4), run after an MCP change
  touches a tree.
- MCP: `_add_items` takes `treeParent` (an id or a `key` of the same call) and `treeLayout`; a node added that way is
  placed by the layout (its `x`, `y` optional), takes its shape and style from its parent when not given;
  `_update_items` takes the three fields (`treeParent: null` takes a node out). `_get_board` returns them. No new
  tool: "add child" is `_add_items` with `treeParent`. Guide topic `whiteboards`: a mind map example.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `tree.ts` (new) | Children, descendants, root of a node; the layout; the next branch color. |
| `Engine.ts` | `Tab` / `Enter` on nodes; layout after each tree change (in the same undo step); collapse toggle; drag with subtree, drop to reparent or reorder; delete subtree; copy remaps. |
| `renderer.ts` | Branch lines under the nodes; the collapse circle and count; hidden nodes skipped. |
| `items/` | Hit test and spatial index skip hidden nodes. |
| `export/` | Branch lines and hidden nodes in SVG and PNG. |
| `components/text` | `Tab`, `Enter`, `Shift+Enter` in a node's editor (D6). |

### Web (`components/`, `pages/`)

- Style panel on a root: layout (right, both, down). Shortcuts dialog: `Tab`, `Enter`, collapse. i18n en and pt-BR.

## Tests

- Backend unit: the fields checked (missing parent, cycle, layout on a non-root, a frame as node); delete removes the
  subtree; the layout for each direction on a small tree (same cases as the engine's); child shape and color.
- Integration: MCP builds a mind map with keys in one `_add_items` call, reads back the laid out positions; moves a
  node with `treeParent`; collapses one.
- Engine (Vitest): `Tab` and `Enter` add a child and a sibling, one undo step each; layout in the three directions
  (same cases as the backend's); collapse hides and counts; drop reparents and reorders; no cycle when dropped on its
  own subtree; delete removes the subtree; copy remaps; branch colors.

## Budgets

The 5,000-item board gets a 500-node mind map: open, pan, zoom, drag the root, and adding a child to it (layout of
500 nodes under one frame, 16 ms), numbers in the project README.

## Docs in W3

- The module docs: overview (trees, keys, layouts, collapse), data model (the three fields, `child` in the catalog),
  API reference, the guide topic.
- This project's README: W3 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `npm run lint`, `npm test` and
`npm run build` in client-web; the board checked in the browser (light and dark).
