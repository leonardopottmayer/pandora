# Whiteboards Q7 — shape libraries: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §3 (diagrams), §4 (shapes), §5 (shape
registry), §6, §7 Q7. Builds on [Q1](q1-contract.md) to [Q6](q6-contract.md) as built (see their "As built"
sections). Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and
client-web/DESIGN.md first.

**Done when:** each library below is picked from a shapes panel, drawn, resized, rotated, styled, connected (its
anchors on the outline), exported to PNG, SVG and PDF, and reopened as it was; shapes with several text parts (a UML
class, an ER entity, an org chart card) edit each part in place; a swimlane holds the items dropped in its lanes and
moves them with it; UML, ER and BPMN connector ends draw and export; each library has a built-in template; an agent
lists the libraries and draws an ER and a UML diagram through MCP with the right default sizes; engine and backend
tests pass; the §6 budgets still hold on the 5,000-item board with library shapes mixed in, and the numbers are in the
project README.

## Decisions (confirmed 2026-12-09)

| # | Question | Decided |
|---|---|---|
| D1 | Shapes with several text parts (UML class: name, attributes, methods; ER entity: name, attributes; org card: name, role) | **Text sections**: a shape declares named sections and where each sits; the item keeps its first section in `text` (as now) and the others in `sections: { "<key>": rich text }`. A double-click edits the section under the pointer; MCP takes `sections` beside `text`. Sections keep the shape's proportions (a fixed header, the rest split by the shape); the user resizes the box (`ponytail:` growing the box to fit its text comes when it is missed). |
| D2 | Swimlanes and BPMN pools | **A new container type, `swimlane`**: a titled pool split into lanes (`lanes: [{ title, size }]`, horizontal or vertical); items dropped in it join it like a frame (Q4 D3) and move with it, but unlike a frame it sits inside a frame (so a slide can hold one) and is not a slide. Lanes are added, removed, renamed and resized from the pool (the line between two lanes is dragged); a lane's items are found by position, not stored. |
| D3 | Where shape names and default sizes live, for MCP | **A catalog in the backend** (`shapes.json` in the Domain's resources: name, library, default size, sections): `add_items` takes each shape's default size, the guide lists it, `list_shape_libraries` returns it, and an engine test reads the same file to check that the engine draws every shape in it and nothing else. The engine itself does not import it (spec §3, product later). |
| D4 | How the user picks among ~60 shapes | **The toolbar keeps the basic shapes and a "More shapes" button** opening a panel with one section per library, a search box and the shapes drawn as icons by the engine itself (no hand-drawn icon per shape); the last library shape used takes a slot in the toolbar. |

## Libraries

Names are `library.name` (spec §4). Every shape draws through its outline (so SVG export, hit-testing and anchors work
as for the basic shapes); details inside (a BPMN marker, a UML stick figure) are drawn by an optional `decorate`.

| Library | Shapes |
|---|---|
| `flowchart` | `process`, `decision`, `terminator`, `data` (parallelogram), `document`, `multi-document`, `predefined`, `manual-input`, `manual-operation`, `preparation` (hexagon), `database` (cylinder), `delay`, `display`, `merge`, `connector` (small circle), `off-page`, `annotation` (open bracket) |
| `org` | `person` (sections: name, role; a color band on top), `team`, `vacancy` (dashed) |
| `mindmap` | `root`, `topic`, `subtopic` (text over an underline, no box) |
| `bpmn` | `task`, `subprocess` (with its + marker), `start-event`, `intermediate-event`, `end-event`, `gateway-exclusive`, `gateway-parallel`, `gateway-inclusive`, `gateway-event`, `data-object`, `data-store`, `annotation`, `group` (dashed); pools and lanes are D2 |
| `uml` | `class` (sections: name, attributes, methods), `interface` (`«interface»` over the name), `enum`, `note` (folded corner), `package`, `component`, `actor` (stick figure, name under it), `use-case`, `state`, `initial`, `final`, `bar` (fork/join), `object` |
| `er` | `entity` (sections: name, attributes), `weak-entity` (double border), `relationship` (diamond), `attribute` (ellipse), `key-attribute` (underlined) |
| `swimlane` | D2: the `swimlane` item type, not a shape |

Each library may set a default style per shape (BPMN start event green, end event red, UML note yellow…), always
palette names.

### Connector ends

New arrowheads, all drawn as heads on either end (open ones filled with the board's background):

- `triangle-open` (UML inheritance and realization), `diamond-open` (aggregation; `diamond` stays for composition),
  `circle-open` (BPMN message flow's start).
- Crow's foot: `er-one`, `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many`.

The style panel shows the heads of the libraries on the board first.

## Board document

Stays **format version 1**; Q1–Q6 boards are valid Q7 boards.

```json
{ "id": "…", "type": "shape", "shape": "uml.class", "x": 0, "y": 0, "w": 220, "h": 180, "rotation": 0, "z": 4,
  "text": [/* name */], "sections": { "attributes": [/* rich text */], "methods": [/* rich text */] },
  "style": { "fill": "white", "stroke": "gray" } }

{ "id": "…", "type": "swimlane", "x": 0, "y": 0, "w": 1200, "h": 600, "rotation": 0, "z": 2, "parent": "frame-id",
  "title": "Order", "direction": "horizontal",
  "lanes": [{ "title": "Customer", "size": 200 }, { "title": "Shop", "size": 400 }], "style": { "fill": "white" } }
```

- `sections` keys are the shape's own (the catalog lists them); an unknown key is kept and not drawn.
- A swimlane's lane sizes add up to its height (horizontal) or width (vertical); resizing the pool scales them.
- Items in a swimlane name it as `parent`; a swimlane may name a frame as its parent, nothing deeper.

## Backend

- **Catalog** (D3): `Domain/Shapes/shapes.json`, read once; `BoardItems.BasicShapes` gives way to it. Shapes outside
  it are still kept (spec §4, "unknown is kept"), so a newer engine never loses data.
- `BoardItems.Add` / `Update`: a shape's default size from the catalog; `sections` (rich text per key, only keys the
  shape has); the `swimlane` type (title, direction, lanes, fill; a parent that is a frame); the new arrowheads.
- `BoardDocument.Check`: `sections` is an object of rich text; a swimlane's lanes are non-empty with positive sizes;
  its parent, if any, is a frame.
- **Plain text** for MCP reads: sections follow the main text, one per line, `key: text`.
- **Templates** (Q6 files): `flowchart` moves to `flowchart.*` shapes, and new ones: Org chart, Mind map, BPMN
  process (with a pool), UML class diagram, ER diagram, Cross-functional flowchart (swimlanes). Each passes
  `BoardDocument.Check` and uses only catalog shapes (a test).
- **MCP**: `whiteboards_list_shape_libraries` (libraries, shapes, default sizes, sections, connector ends);
  `add_items` / `update_items` take `sections`, `swimlane` items and the new ends. Guide topic `whiteboards`: a
  "Shape libraries" section (how to name a shape, sections, swimlanes, which ends for UML/ER/BPMN, one short example
  per kind) instead of the basic shapes' list.

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `registry.ts` | `ShapeDefinition` gains `defaultSize`, `style` (defaults), `sections` (key and box for a size) and `decorate(ctx, w, h, env)` for the inside details. |
| `shapes/<library>.ts` | One file per library, each a list of definitions registered in `builtins.ts`, like `basic.ts`. |
| `items/shape/` | Draws the decoration and each section's text and divider lines; text boxes per section; hit-testing which section is under a point. |
| `items/swimlane/` | The new container: draws the pool and lane headers, joins items on drop, lane handles, resizing scales lanes; anchors like a shape. |
| `items/connector/` | The new heads, with their insets. |
| `Engine.ts` | Editing a section (double-click picks it); lane commands (add, remove, rename, resize) as patches with their inverse. |
| `shapeIcon.ts` | Draws a shape small into a canvas for the panel and the toolbar (D4), so no icon is drawn twice. |

### Web (`components/`)

- `ShapesPanel`: libraries, search, shapes as icons, keyboard reachable; the toolbar's last-used slot (D4).
- Style panel: the new heads; a swimlane's direction and "add lane".
- i18n en and pt-BR: library and shape names, sections, the new heads, swimlane labels, template names.

## Tests

- Engine (Vitest): every catalog shape is registered and every registered shape is in the catalog (reading the
  backend's `shapes.json`), with its default size and sections; each shape's `contains` agrees with its outline on a
  grid of points (one generic test over all shapes); anchors lie on the outline; sections tile the text area without
  overlapping; swimlane joining and lane resize; the new heads' insets; SVG export holds a decorated shape and a
  swimlane.
- Backend unit: catalog defaults in `Add`; `sections` and `swimlane` validation; templates use catalog shapes only.
- Backend integration (MCP): list the libraries; draw an ER diagram (entities with attribute sections, crow's foot
  ends) and a UML class diagram, and read them back as text.

## Budgets (spec §6)

As before on `?bench=5000`, with the generator mixing in library shapes, sections and a few swimlanes. Numbers go to
the project README under Measurements.

## Out of Q7

Auto-sizing to text, table shapes with rows as items, UML sequence diagrams drawn by hand (they come from code in
Q9), BPMN task-type markers (user, service, script…), icon and cloud-architecture libraries (AWS, Azure…), user
shape libraries, network diagrams.

## Docs in Q7

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): the libraries, sections, swimlanes, the new tool.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets.

## As built

- **Lane sizes are relative** to each other: they need not add up to anything, and resizing the pool needs no change
  to them. Dragging the line between two lanes writes their sizes in board units. Lanes are at most 20.
- **Compartments share the height by their lines** (at least one each), so a class with three attributes and one
  method gives the attributes three quarters; equal parts cut lines off. Sections are drawn from the left, whatever
  the main text's alignment.
- **Small shapes write under themselves**: BPMN events, gateways, data objects and stores, the UML actor and the
  initial and final states keep their text in a band below the shape.
- **Layers** replace the frames' `below` flag: an item type has a `layer` (frames 0, swimlanes 1, the rest 2), and the
  drawing order is layer, then `z`.
- **Landing**: an item dropped in a swimlane joins it before the frame around it; a swimlane lands only in frames. A
  new swimlane takes in the free items under it and those of the frame it is drawn in.
- **Default names** of a new swimlane and its lanes are English ("Pool", "Lane 1"), like a new frame's ("Frame 1").
- **Icons**: the shapes panel and the toolbar draw each shape with the engine (`shapeIcon.ts`); the swimlane has a
  small SVG of its own.
- The ER template and the MCP guide's ER example use the crow's foot ends; the Chen shapes (relationship, attribute)
  stay in the library for those who draw that way.
