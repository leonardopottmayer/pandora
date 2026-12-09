# Whiteboards Q3 — connectors: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §4 (connectors), §5 (hit-testing,
connector routing), §6, §7 Q3. Builds on [Q1](q1-contract.md) and [Q2](q2-contract.md) as built (see their "As
built" sections). Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and
client-web/DESIGN.md first.

**Done when:** two items are connected by dragging from one to the other; a connector is straight, curved or elbow,
with arrowheads at either end and a rich-text label; moving, resizing or rotating an item keeps its connectors
attached and re-routed in the same frame; a connector is selected, restyled, re-attached and deleted, each with undo;
an agent connects two items, changes and removes a connector through MCP; routing and backend tests pass; the §6
budgets are met on the 5,000-item board **with connectors** and the numbers are in the project README.

## Decisions (confirmed 2026-12-08)

| # | Question | Decided |
|---|---|---|
| D1 | A connector's place in the document | **No `x`/`y`/`w`/`h`/`rotation`**: its geometry comes from its ends. The backend and the web's parser stop requiring those fields for a connector. Storing the path's box instead would carry derived data that goes stale when MCP moves a shape, and make agents send numbers that mean nothing. |
| D2 | Ends not attached to an item | **An end is attached (`{ "item", "anchor" }`) or a free point (`{ "x", "y" }`)**: a connector can be drawn into empty space, and detached by dragging its end away. |
| D3 | Deleting an item that has connectors | **Its connectors are deleted with it**, in the same undo step, in the web and through MCP. |
| D4 | Adding shapes and their connectors in one MCP call | **`whiteboards_add_items` takes an optional `key` per item**, and a connector's end may name a `key` of the same call: one call draws a whole diagram, one undo. |
| D5 | Bending a connector by hand | **Not in Q3**: routing is automatic only; it can come later as a `points` field. |

## Scope of Q3

- Item type `connector`, registered like the others (`engine/items/connector/`); the core does not name it, except
  where the registry gains a seam (below).
- **Ends**: attached to a sticky or a shape with an anchor, or a free point (D2). A connector does not attach to
  another connector, nor to itself. Anchors: `auto`, `top`, `right`, `bottom`, `left`. The four sides are points of
  the shape's outline (each shape says where, so a triangle's `top` is its apex) and turn with the item's rotation.
  `auto` picks, for straight and curved, the point where the line between the two centers crosses the outline; for
  elbow, the side facing the other end.
- **Routing**: `straight`; `curved` (a cubic curve leaving each end along its side's normal); `elbow` (horizontal and
  vertical segments, leaving each end along its side's normal, going around the two end items, never through them;
  other items are not avoided).
- **Arrowheads**: `startArrow` and `endArrow`, each `none`, `arrow` (open), `triangle` (filled), `circle` or
  `diamond`. New connectors: start `none`, end `triangle`.
- **Line**: `stroke` (palette name or hex, default `gray`), `strokeWidth` (`s` 1.5, `m` 2.5, `l` 4 board units;
  default `m`), `dash` (`solid`, `dashed`, `dotted`).
- **Label**: rich text (Q2's format, Q2's editor), centered on the path's midpoint, on a patch of the board's
  background so the line does not cross it; as wide as its longest line, at most 240 units, wrapping beyond that.
- Out of Q3: bending by hand (D5), connecting to connectors, avoiding other items, several labels or moving the label
  along the line, "drag a connector into empty space to create a shape", connection points beyond the four sides.

## Board document

Stays **format version 1**; Q1/Q2 boards are valid Q3 boards.

```json
{ "id": "…", "type": "connector", "z": 7,
  "from": { "item": "a1…", "anchor": "right" },
  "to": { "x": 640, "y": 120 },
  "routing": "elbow",
  "style": { "stroke": "gray", "strokeWidth": "m", "dash": "solid", "startArrow": "none", "endArrow": "triangle" },
  "label": [{ "type": "paragraph", "content": [{ "text": "yes" }] }] }
```

With D1-A a connector has `id`, `type` and `z` but no `x`, `y`, `w`, `h` or `rotation`. Every other item type keeps
needing them. Fields a connector does not know are kept, as for any item.

## Backend

- `BoardDocument.Check`: items of type `connector` skip the position and size fields; their `from` and `to` must each
  be either `{ item, anchor? }` naming another item of the document that is not a connector, or `{ x, y }` numbers;
  `anchor` one of the five names; `routing`, `style.startArrow`, `style.endArrow`, `style.strokeWidth`, `style.dash`
  from their lists when present; `stroke` a color; `label` checked as text (`BoardText`). A failure is 422
  `Whiteboards.InvalidDocument` naming the item.
- `BoardItems` (Domain/Documents): `Add` takes connectors (defaults: anchors `auto`, routing `straight`, the arrows
  above), and an optional `key` per new item resolved within the call (D4); `Update` changes `from`, `to`, `routing`,
  `label` and the line style; `Delete` also deletes the connectors attached to a deleted item (D3) and returns their
  ids.
- MCP: `whiteboards_add_items` and `whiteboards_update_items` take connectors (`type: "connector"`, `from`, `to`,
  `routing`, `label`, `stroke`, `strokeWidth`, `dash`, `startArrow`, `endArrow`, and `key`); `whiteboards_delete_items`
  says it removes attached connectors too; `whiteboards_get_board` lists connectors with their ends, routing, style
  and label (`label` + `plainLabel`), and no position or size. No new tool.
- Guide topic `whiteboards`: a "Connectors" section: ends, anchors, routing, arrows, a two-shapes-and-an-arrow example
  in one call with `key`s, and that deleting a shape deletes its connectors.

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `registry.ts` | `ItemTypeDefinition` gains optional `bounds(item, store)` (a type whose box is computed from other items), `hitTest` gets the store too, `handles` (`'box'` for resize/rotate, `'ends'` for a connector's two ends), `anchors?(item)` for what can be connected to (stickies and shapes), and `labelBox?` for a text slot that is not the item's box. `ShapeDefinition` gains `anchors(w, h)`, default the box's side midpoints. New `StyleKey`s: `routing`, `strokeWidth`, `dash`, `startArrow`, `endArrow`. |
| `model.ts` | `parseDocument` keeps items without a position when their type computes its bounds; `ConnectorEnd` type. |
| `store.ts` | Keeps who is attached to whom (item id → connector ids). Setting an item re-computes the boxes of its connectors (their place in the spatial index); removing one is the command's job (below). |
| `items/connector/` | The definition: route, draw (line, dash, arrowheads, label), hit-test near the path (tolerance in screen pixels), bounds of path + arrowheads + label. |
| `items/connector/routing.ts` | Pure functions: anchor points and normals of an item (rotation included), `auto` resolution, straight, curved and elbow paths, the path's midpoint. Cached per connector by its ends' geometry. |
| `Engine.ts` | Connector tool (toolbar; tool shortcuts are Q4): drag from an item or empty space to an item or empty space. With the select tool, hovering a sticky or shape shows its four anchors; dragging from one draws a connector. Dropping on an item attaches to the anchor under the pointer, else `auto`, highlighting the target. A selected connector shows its two ends; dragging one re-attaches or frees it. Double-click edits the label. Deleting items also deletes their connectors (one `Batch`). Moving a selection moves free ends of selected connectors; attached ends follow their items. |
| `renderer.ts` | While dragging, connectors attached to dragged items move to the top layer with them, so the scene is not redrawn per frame. |

### Web (`components/`, `pages/`)

- Toolbar: the connector tool. Style panel for a connector: stroke color, width, dash, routing, start and end arrows.
- Label editing reuses `RichTextEditor` at the label's box; an empty label is removed.
- i18n en and pt-BR for the new labels.

### Board generator

`generateBoard` connects about a third of the items to a neighbour (mixed routing, some labels), so the budgets
measure connectors.

## Tests

- Backend unit: connector check (free and attached ends, unknown item, end on a connector, bad anchor, routing, arrow,
  label), a connector without position passes, a sticky without position still fails, `key` resolution, deleting a
  shape deletes its connectors.
- Backend integration: one MCP call adds two shapes and a connector between them by `key`; `get_board` reads it;
  deleting one shape removes the connector.
- Engine (Vitest): anchors with rotation, `auto` on straight and elbow, elbow paths for the four side pairs and for
  overlapping items (never through an end item), curved control points, hit-testing near a line, connector bounds,
  moving and resizing an item updates its connectors, delete + undo brings the connectors back.

## Budgets (spec §6)

As Q1/Q2, on `?bench=5000` with connectors: pan, zoom, drag one and many items (their connectors re-routed each
frame), resize at 60 fps; opening under 1 s. Numbers go to the project README under Measurements.

## Docs in Q3

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): connectors in the quick facts.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets; the
user reviews before the commit.

## As built

Differences from the plan above, found while building (2026-12-08):

- `routing` lives at the top of the item (not in `style`); the style panel still sets it, as a line setting.
- The label is laid out in a 240 x 80 box centred on the middle of the line, in font size `s`, on a patch of the
  board's own color; its editor has no alignment buttons.
- Hover shows four connection dots 14 px outside the item's sides; dragging from one starts a connector, and letting
  go over another item attaches it there (`auto`, or that side when dropped within 12 px of the middle of a side). The connector tool draws from any point.
- `auto` takes the facing side for elbows and the point on the outline toward the other end for straight and curved
  lines; a triangle's own spots are its apex and the middle of its slanted sides.
- Moving a connector moves only its free ends; a connector with both ends attached stays with its items.
- The bench generator joins a third of the items to their right-hand neighbour, so `?bench=5000` holds 5,000 items
  plus about 1,660 connectors.
