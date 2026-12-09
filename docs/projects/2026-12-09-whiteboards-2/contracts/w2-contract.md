# Whiteboards 2 W2 — faster connecting: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1 and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** a click on a selected item's side dot creates a connected copy of it on that side, in text editing,
and the copy's preview shows while the dot is hovered; dragging the dot still draws a free connector as today; a
connector is bent by dragging the handle in the middle of a segment, a bend is removed by double-clicking it, and
"Reset path" removes them all; connectors that cross show a small jump on the board where the jumps are turned on;
every action has undo; an agent bends a connector through MCP; engine and backend tests pass; the budgets are met on
the 5,000-item board and the numbers are in the project README.

## Decisions (confirmed 2026-12-09)

| # | Question | Options | Decided |
|---|---|---|---|
| D1 | What quick add creates | **A** a copy of the item: same type, shape, size and style, empty text; 80 board units away on that side (pushed further while it would overlap another item, up to 10 tries); a connector with the default style, `anchor` set to the two facing sides. **B** a small menu on the dot to pick the shape first (like the toolbar's shapes). | **A**: one click is the point; the shape changes later in the style panel. B can come later on a long press. |
| D2 | How a bend is stored | **A** `waypoints` on the connector: a flat list of board coordinates `[x1, y1, x2, y2, …]` (up to 50 points) the line passes through, in order; they stay where they are when the end items move, and move with the connector when it moves with both of its ends. **B** points relative to the line between the ends (they stretch when an end moves). | **A**: what Miro and Lucid do; simple to store and for an agent to write. A new name, not `points`, because a pen's `points` are 0–1 inside its box. |
| D3 | Bends and the three routings | **A** all three: straight becomes a polyline through the waypoints; elbow keeps right angles (each waypoint fixes a segment, dragging an elbow segment moves it sideways); curved passes a smooth curve through them (Catmull-Rom). **B** elbow only (drag a segment), straight and curved stay as they are. | **A**: bending a straight line around an item is the common case. Changing the routing clears the waypoints. |
| D4 | Where line jumps apply | **A** a board setting `board.lineJumps` (off by default), in the board menu: when on, a connector draws a small arc where it crosses a connector below it (lower `z`). **B** always on. **C** a style of each connector. | **A**: off keeps today's boards unchanged and the cost away; one switch for a diagram is what it is used for. |

## Scope of W2

- **Quick add** (D1): the select tool shows the four dots on a single selected connectable item (as hover does today);
  hovering a dot draws the copy and its connector faded; a click (no drag) creates both in one undo step, selects
  the copy and opens its text editing; a drag from the dot draws a connector as today. Not for locked items, frames,
  swimlanes, images or pen strokes.
- **Bending** (D2, D3): a selected connector shows a small handle at the middle of each segment (and on each
  waypoint); dragging a middle handle adds a waypoint there, dragging a waypoint moves it (snapping to the grid
  guides like items), double-clicking one removes it. Style panel: "Reset path" when it has waypoints. The label stays
  at the middle of the whole path. Not on a locked connector.
- **Line jumps** (D4): crossings found only among connectors drawn in the frame (through the spatial index), straight
  and elbow segments only (a curve is crossed without a jump); the arc radius follows the stroke width. Exports draw
  them the same in PNG, SVG and PDF.

## Board document

- Connector: `waypoints` (a flat list of numbers, even count, 2 to 100 numbers), absent when there are none.
- `board.lineJumps` (boolean), absent means off.

## Backend

- `BoardItems`: `waypoints` checked on add, update and whole-document saves (connectors only, finite numbers, even
  count, at most 50 points); changing `routing` through `_update_items` clears them unless the same call sets them.
- `BoardDocument.Check`: `board.lineJumps` is a boolean.
- MCP: `_add_items` and `_update_items` take `waypoints` (`[]` clears them); `_get_board` returns them;
  `whiteboards_update_board_settings` takes `lineJumps`. Guide topic `whiteboards`: bending a connector, line jumps.
  Quick add is a web gesture: an agent already adds an item and a connector in one `_add_items` call.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `items/connector/routing.ts` | Routes through waypoints for each routing; the crossing points of two straight runs. |
| `items/connector/connector.ts` | Placement with waypoints (bounding box, label at the middle); drawing the jumps. |
| `Engine.ts` | Quick add (hover preview, click, placement past other items); bend handles (add, move, remove, reset); moving a connector with both ends moves its waypoints; changing routing clears them. |
| `renderer.ts` | The quick-add preview, the bend handles, the jumps pass over the visible connectors. |
| `export/` | Waypoints and jumps in SVG. |

### Web (`components/`, `pages/`)

- Style panel: "Reset path". Board menu: "Line jumps" switch. Shortcuts dialog: the quick-add click. i18n en and
  pt-BR.

## Tests

- Backend unit: `waypoints` (good, odd count, too many, on a non-connector), routing change clears them,
  `board.lineJumps`.
- Integration: MCP adds a connector with waypoints, reads it back, clears them; sets `lineJumps`.
- Engine (Vitest): quick add places the copy on the right side and past an item in the way, one undo step; a
  straight, elbow and curved route pass through their waypoints; adding, moving and removing a bend, one undo step
  each; moving a connector with its ends moves its waypoints; routing change clears them; the crossing of two
  segments and the jump drawn only on the upper connector.

## Budgets

The 5,000-item board with line jumps on and a tenth of the connectors bent: open, pan, zoom and drag, numbers in the
project README.

## Docs in W2

- The module docs: overview (quick add, bending, line jumps), data model (`waypoints`, `board.lineJumps`), API
  reference, the guide topic.
- This project's README: W2 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `npm run lint`, `npm test` and
`npm run build` in client-web; the board checked in the browser (light and dark).
