# Whiteboards Q1 — module, engine base, shapes and sticky notes: contract

Repo G:\dev\pandora, branch `feat/whiteboards` (from `dev`). Spec: [spec.md](../spec.md) §3–§8, §7 Q1. Read
CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md, client-web/DESIGN.md and
docs/architecture/en/mcp-server.md first. Copy the **Goals** module for the backend shape (one owner per row, no
membership, `[RequiresPermission]` on commands, controller with envelopes, MCP tools in `Presentation/Mcp`) and its
tests.

**Done when:** a board is created, filled with shapes and sticky notes, closed and reopened exactly as it was;
undo/redo works across every action; an agent fills a board through MCP (integration test, and once by hand with
Claude Code against the local API); engine tests pass; the §6 budgets are met on the 5,000-item board and the numbers
are written in the project README.

## Scope of Q1 (decided)

- Item types: `shape` and `sticky`. The `text`, `connector`, `frame`, `image`, `pen` and `group` types come in their
  steps; the registry must take them without touching the core.
- Shape library `basic`: `basic.rectangle`, `basic.rounded`, `basic.ellipse`, `basic.diamond`, `basic.triangle`.
- Text: **plain text typed by the user, stored already in the rich-text format** (paragraphs of runs with no marks),
  so Q2 adds marks without a format migration. Line breaks split paragraphs; words wrap inside the item.
- Style: fill and stroke color from the palette (§"Colors"), and font size (S/M/L/XL). No other style yet.
- Editing: select (click, shift-click to add/remove, marquee), move, resize (8 handles; shift keeps the ratio), rotate
  (handle above; shift snaps to 15°), delete, nudge with arrows (1 px, 10 px with shift), bring to front / send to
  back, undo/redo, edit text (double-click or Enter), Esc leaves text or clears the selection.
- Navigation: pan (space+drag, middle button, trackpad scroll, wheel), zoom to the cursor (ctrl/cmd+wheel, pinch,
  `+`/`-`, `0` = 100%, `1` = fit all), zoom 5%–800%.
- One user per board; no sharing, no thumbnail (Q6), no templates (Q6), no copy/paste or duplicate (Q4).
- Out of the engine on purpose: React, antd, i18n, the query client, anything under `@/` outside
  `modules/whiteboards/engine` (lint rule below).

## Board document (format version 1)

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 1,
      "style": { "fill": "yellow", "fontSize": "m" },
      "text": [{ "type": "paragraph", "content": [{ "text": "Idea" }] }] },
    { "id": "…", "type": "shape", "shape": "basic.diamond", "x": 260, "y": 0, "w": 160, "h": 120,
      "rotation": 0, "z": 2, "style": { "fill": "blue", "stroke": "gray", "fontSize": "m" }, "text": [] }
  ]
}
```

- Common fields, on every item: `id` (string, unique in the board; the web makes `crypto.randomUUID()`, the backend
  `Guid.CreateVersion7()`, both as strings), `type`, `x`, `y`, `w`, `h` (board units, w/h > 0), `rotation` (degrees, 0 ≤ r < 360), `z` (integer,
  higher is on top). Everything else belongs to the type.
- `sticky`: `style.fill` (palette, default `yellow`), `style.fontSize`, `text`. Default 200×200.
- `shape`: `shape` (library name), `style.fill` (default `white`), `style.stroke` (default `gray`), `style.fontSize`,
  `text`. Default 160×100.
- **Colors** are palette names: `white`, `gray`, `black`, `yellow`, `orange`, `red`, `pink`, `purple`, `blue`, `cyan`,
  `green`, `lime`, or a hex `#rrggbb`. The host maps names to theme colors (light and dark).
- **Unknown is kept**: an item whose `type`, or whose `shape`, is not registered is drawn as a dashed placeholder box
  with its type name, can be moved, resized and deleted, and every field it has is saved back untouched. Unknown
  fields on known items are kept too.

## Backend

Projects under `backend/src/Modules/Whiteboards/`, `Pottmayer.Pandora.Modules.Whiteboards.<Layer>`: Abstractions,
Domain, Application, Persistence, Presentation (no Contracts, no Infrastructure in Q1). Wired in `Program.cs`, the MCP
registration, the solution, `appsettings*.json` (`whiteboards` connection string, as the other modules) and the
integration test host. **References only Shared and tars, never another module** (spec §3).

- `WhiteboardsModule` (`Name = "whiteboards"`, `DatabaseKey`, `Schema = "whiteboards"`), `WhiteboardsFeatures.Whiteboards`,
  `WhiteboardsPermissions.Boards` (`whiteboards.boards.read/create/update/delete`), declared in `ApplicationDI` like Goals.

### Migrations (`migrations/migrations/whiteboards/`, timestamps 20261216120000+)

- `create-schema-whiteboards`.
- `wbd001_board`: `id uuid DEFAULT uuid_generate_v7()`, `user_id uuid NOT NULL`, `name VARCHAR(100) NOT NULL`,
  `archived_at TIMESTAMPTZ NULL`, `created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp`,
  `updated_at TIMESTAMPTZ NULL` (also set when the content is saved); `pk_wbd001`, `ix_wbd001_user_id`.
- `wbd002_board_content`: `board_id uuid` (PK, FK wbd001 ON DELETE CASCADE), `document jsonb NOT NULL`,
  `version INT NOT NULL DEFAULT 1`, `updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp`. One row per board,
  created with it (`{"version":1,"items":[]}`).
- Run apply → rollback → apply on the local database.

### Rules

- Boards are the owner's: another user's board is 404 (`FindByIdForUserAsync`).
- **Saving the document** (`PUT boards/{id}/content`): body `{ document, version }`; when `version` is not the stored
  one → 409 `Whiteboards.VersionConflict` (the answer carries the current version); else the document is stored,
  `version + 1`, `wbd001.updated_at` set, in one unit of work. Returns `{ version }`.
- **Document checks** on every write (save and the item commands), and nothing more, so unknown types survive: valid
  JSON object; `version` = 1; `items` an array of at most 50,000 objects; each with a non-empty string `id` (unique),
  a string `type`, numeric `x`, `y`, `rotation`, `z` and positive `w`, `h`; the serialized document at most 10 MB.
  Errors 422 `Whiteboards.InvalidDocument` with the first problem found (`items[12].w must be positive`).
- **Item commands** (used by MCP; the web saves whole documents): `AddItems`, `UpdateItems` (a JSON merge-patch per
  item id; `id` and `type` cannot change), `DeleteItems`. Each reads the document, applies the change on a
  `JsonNode` tree (unknown fields untouched), checks it and saves it with the version it read, in one unit of work;
  on a version conflict it retries once from a fresh read, then answers 409. `AddItems` fills the defaults of the
  known types (size, style, `z` = top + 1, `rotation` 0) and turns a `text` string into the rich-text format.
- Delete is permanent (the web confirms); archive hides the board from the default list.
- Names: 1–100 characters after trimming (`Whiteboards.InvalidName`).

### DTOs

- `BoardSummaryDto(id, name, archived, createdAt, updatedAt, itemCount)` — `itemCount` from
  `jsonb_array_length(document->'items')`.
- `BoardDto(id, name, archived, createdAt, updatedAt, version, document)` — `document` is the raw JSON
  (`JsonElement`), written as is.
- `BoardItemsTextDto(boardId, name, version, items: [{ id, type, shape?, x, y, w, h, text (plain, paragraphs joined
  with \n), fill? }])` — what MCP reads; unknown types listed with their common fields only.

### REST (base `/api/v1.0/whiteboards`)

| Method | Route | Body | Returns | Permission |
|---|---|---|---|---|
| GET | `boards?archived=false` | — | BoardSummaryDto[] (by `updated_at ?? created_at` desc) | read |
| POST | `boards` | `{ name }` | BoardDto | create |
| GET | `boards/{id}` | — | BoardDto | read |
| PUT | `boards/{id}` | `{ name }` | BoardSummaryDto | update |
| POST | `boards/{id}/archive` / `unarchive` | — | BoardSummaryDto | update |
| PUT | `boards/{id}/content` | `{ document, version }` | `{ version }` | update |
| DELETE | `boards/{id}` | — | bool | delete |

Errors (`Domain/Errors/BoardErrors.cs`, both resx, en + pt-BR): `Whiteboards.NotFound`, `Whiteboards.InvalidName`,
`Whiteboards.InvalidDocument`, `Whiteboards.VersionConflict`, `Whiteboards.ItemNotFound`, `Whiteboards.InvalidPatch`.

### MCP tools (`Presentation/Mcp/BoardTools.cs`, `BoardItemTools.cs`)

`whiteboards_list_boards`, `whiteboards_get_board` (items as text, `BoardItemsTextDto`), `whiteboards_create_board`,
`whiteboards_rename_board`, `whiteboards_archive_board`, `whiteboards_unarchive_board`, `whiteboards_delete_board`,
`whiteboards_add_items` (a list: `type` sticky|shape, `shape?`, `x`, `y`, `w?`, `h?`, `text?`, `fill?`, `stroke?`;
returns the new ids), `whiteboards_update_items` (a list: `id` plus any of `x`, `y`, `w`, `h`, `rotation`, `text`,
`fill`, `stroke`, `shape`), `whiteboards_delete_items` (ids). Descriptions name the basic shapes and the palette.

A `whiteboards` topic in the MCP guide (`Host/Mcp/Guide/whiteboards.md`, listed in the server instructions):
coordinates (x right, y down, board units ≈ pixels at 100%), the default sizes, the palette, how to lay out a
row or a grid with a gap of 40, that ids come from `whiteboards_get_board`.

## Frontend (`client-web/src/modules/whiteboards`)

### Engine (`engine/`, plain TypeScript)

| File / folder | Holds |
|---|---|
| `model.ts` | `BoardDocument`, `BoardItem` (common fields + `[key: string]: unknown`), `RichText` types, `parseDocument` (keeps unknown fields), `emptyDocument` |
| `host.ts` | `EngineHost`: `color(name): string`, `fontFamily`, `onChange(doc)`, `onSelectionChange(ids)`, `onEditText(item, rect)` (the React overlay opens), `devicePixelRatio()` |
| `registry.ts` | `ItemTypeDefinition` (`type`, `defaults()`, `bounds(item)`, `draw(ctx, item, view)`, `hitTest(item, point, tolerance)`, `textBox(item)` or null, `resize?` rules, `styleOptions` the panel shows) and `ShapeDefinition` (`name`, `library`, `path(w, h): Path2D`-friendly commands, `textBox(w, h)`); `registerItemType`, `registerShape`, lookups; nothing else in the engine names a type |
| `items/sticky/`, `items/shape/`, `items/unknown/` | One definition each, with its tests |
| `shapes/basic.ts` | The five basic shapes |
| `commands.ts` | `AddItems`, `RemoveItems`, `PatchItems` (old and new values of the fields touched), `Batch`; `History` with undo/redo (cap 500 entries); dragging records one entry when the drag ends |
| `viewport.ts` | Pan, zoom to a point, screen ↔ board, fit |
| `spatial.ts` | A uniform grid index (cells of 512 board units) of item bounds, updated per command. `ponytail:` uniform grid; an R-tree if very uneven boards measure slow |
| `textLayout.ts` | Wraps the rich text into lines with `measureText`, cached per item until its text, size or font size change |
| `renderer.ts` | Two stacked canvases (scene, interaction); draws on `requestAnimationFrame` only when dirty; culls with the index; level of detail under 30% zoom (text as gray bars, no strokes under 2 px) |
| `tools/` | Select (click, marquee, move, resize, rotate), create sticky, create shape; each tool is pointer/keyboard handlers over the engine |
| `Engine.ts` | Wires the above: `new Engine(container, host, doc)`, `setTool`, `undo`, `redo`, `deleteSelection`, `setStyle`, `setText`, `zoomTo`, `fit`, `getDocument`, `destroy` |
| `testing/generateBoard.ts` | The 5,000 and 20,000-item boards (shapes and stickies with text) for tests and the budget check |

ESLint: files under `engine/` may not import from outside `engine/` (`no-restricted-imports` with a pattern), so
the engine stays extractable.

Vitest (jsdom, canvas mocked where needed): `parseDocument` keeps unknown fields and items; commands and their
inverses (add, remove, patch, batch, undo/redo order); viewport math; spatial index (query a rectangle, update on
move); hit-testing of each basic shape (inside, edge tolerance, rotated); text wrapping (a long word, line breaks);
registry (an unknown type falls back to the placeholder).

### Pages and wiring

- Navigation: module `whiteboards`, feature `whiteboards`, label "Quadros" / "Whiteboards", one screen
  `/whiteboards` with `permission: 'whiteboards.boards.read'`; in the Ctrl K search like the other screens.
- `/whiteboards` — the list, copying the closest list screen in DESIGN.md: heading with "New board", search by name,
  "Archived" toggle, rows with name, item count and "edited …"; row menu: rename, archive/unarchive, delete
  (confirm). An empty state with "New board".
- `/whiteboards/:id` — full-height board page (no page padding): a slim top bar (back, name editable in place, save
  state "Saved" / "Saving…" / "Not saved — retry", undo/redo buttons, zoom menu), the floating toolbar on the left
  (select, sticky, shape with the basic shapes), the style panel floating over the selection (fill, stroke, font
  size, front/back), the text overlay (a `textarea` with the same font, size, padding and width as the engine's text
  box, so the text does not move).
- **Autosave**: 1.5 s after the last change, and on leaving the page or hiding the tab (`fetch` with `keepalive`).
  One save in flight at a time; changes during a save go in the next one. On 409 the page shows "This board changed
  somewhere else" with "Reload" (keeps nothing local) — no merge in Q1.
- Theme: the host maps palette names to colors that read in light and dark (DESIGN.md tokens); the canvas background
  follows the theme, with a dot grid that fades out when zoomed far out.
- i18n keys under `whiteboards.*` in pt-BR and en (inserted, not re-serialized).
- Feature flag and permission hide the module as for the others.

## Budgets (spec §6)

With `generateBoard(5000)` loaded through a dev-only query flag (`?bench=5000`, removed from production builds):
pan, zoom, dragging 1 and 200 items, resizing at 60 fps (Chrome performance panel, no long frames over 16 ms during
the gesture); typing shows each key at once; opening a saved 5,000-item board usable in under 1 s (API + parse + first
draw). The numbers go into the project README under "Measurements". If a budget fails, Q1 is not done.

## Docs in Q1

- This contract, the project README's step table (Q1 built, with the commit) and Measurements.
- `docs/architecture/{en,pt-BR}/mcp-server.md`: the new tools and the `whiteboards` guide topic.
- The module docs (`docs/modules/whiteboards`) wait for Q11, but a short README there says the module exists, what Q1
  does and links the project.

## Checks before the commit

Backend build; unit tests (`Pottmayer.Pandora.Modules.Whiteboards.Tests`: document checks, item commands, merge
patch keeps unknown fields); integration tests (`IntegrationTests/Modules/Whiteboards`: REST CRUD, owner isolation,
version conflict, MCP tools add/update/delete and get as text); migris apply → rollback → apply; frontend lint,
typecheck and vitest; the browser check of "done when" and the budgets.

## As built (differences from this contract)

- **Item count is a column** (`wbd001.item_count`, updated on every save) instead of `jsonb_array_length` in the list
  query: the list never reads the documents.
- **`UpdateItems` takes typed fields** (`x`, `y`, `w`, `h`, `rotation`, `text`, `fill`, `stroke`, `shape`; only the
  ones given change) instead of a JSON merge-patch per item: an agent gets a schema it can follow, and the type's other
  fields are still kept untouched.
- **The 409 does not carry the current version**: the page reloads the board anyway (no merge in Q1).
- **Resize and rotate work on one selected item**; a multi-selection moves, restyles, reorders and deletes together.
- **The engine's registry** is a little different from the table above: `ItemTypeDefinition` has `defaultSize`,
  `create(options)`, `draw(item, env)`, `hitTest(item, local, tolerance)` (the point already in the item's frame),
  `textBox(item)` and `styles`; `ShapeDefinition` has `outline(path, w, h)` (any `CanvasPath`), `contains(w, h, x, y)`
  and `textBox(w, h)`. Unknown types go to a registered fallback type.
- **The text editor is a plain textarea** over the item's text box; rich text editing is Q2.
- **The last save on closing the tab** uses `fetch` with `keepalive`, which browsers cap at 64 KB; a bigger board
  relies on the autosave that ran 1.5 s after the last change (and the browser asks before leaving with unsaved changes).
