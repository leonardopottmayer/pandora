# Whiteboards Q6 — export, present mode and templates: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §3 (presentation), §5 (SVG exporter),
§6, §7 Q6, §8 (templates). Builds on [Q1](q1-contract.md) to [Q5](q5-contract.md) as built (see their "As built"
sections). Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and
client-web/DESIGN.md first.

**Done when:** the whole board, a frame and the selection export to PNG, SVG and PDF, and each export looks like the
board (text breaks on the same lines, images and pen strokes included, light background); a board with frames
presents them in order, full screen, moving with the keys and the mouse, and the order is changed from a frames
panel; a board is created from a built-in template and from one saved by the user; an agent sees a picture of a board
or a frame and creates a board from a template through MCP; engine and backend tests pass; the §6 budgets still hold
on the 5,000-item board and exporting it is timed; the numbers are in the project README.

## Decisions (confirmed 2026-12-08)

| # | Question | Decided |
|---|---|---|
| D1 | How an agent gets a picture of a board (the MCP "export"), when only the browser can draw one | **The board's last picture, saved by the web**: after a save the web renders a PNG of the board (at most 2048 px on its longer side, at most once a minute and when the board is closed) and uploads it; a tool returns it, or a frame cut out of it, as an image the agent sees, saying which version it shows and whether the board changed since. It also gives the board list its thumbnail (spec §8). An agent's own edits show only once the board is opened in the web (`ponytail:` a headless browser in the backend, if agents need fresh pictures). |
| D2 | Where templates live | **As boards**: a `kind` column on `wbd001_board` (`board` or `template`); "save as template" copies a board into a template, and "new from template" copies it back, images shared by id (Q5 D2). The board list hides templates; a templates gallery shows them. Built-in templates are JSON files shipped with the backend, read-only. |
| D3 | How the PDF is made | **One page per frame (or one page for the board or selection), each an image drawn by the engine, written by a small PDF writer of our own** (JPEG pages): no dependency, looks exactly like the PNG; its text cannot be selected or searched. |

## Scope of Q6

- **Export** (a menu on the board's header, and Ctrl+Shift+E): what (the whole board, the selected frame, the
  selection), the format (PNG, SVG, PDF), and for PNG the scale (1x, 2x, 4x, capped at 8,192 px on the longer side)
  and a transparent background or not. Always in the light theme, so an export does not depend on who made it. A
  margin of 40 units around what is exported. The file is named after the board (and the frame).
- **PNG**: the same renderer drawing into an offscreen canvas at full detail (no far-zoom simplification), images in
  their original size; exports bigger than one canvas are drawn in tiles and stitched.
- **SVG**: each item type writes its own SVG (spec §5, `toSvg` in the registry): shapes as paths, text as lines of
  `<text>` with `<tspan>`s for marks at the positions our layout found (so they break the same), connectors as paths
  with their heads, images embedded as data, pen strokes as paths. Fonts are named, not embedded. An item type without
  `toSvg` exports as its box with a note in a comment.
- **PDF**: D3.
- **Present mode** (a button on the header, and Ctrl+Enter): full screen, one frame at a time fit to the screen, in the
  frames' order. Next with →, ↓, Space, Page Down or a click; back with ←, ↑, Page Up; Home and End; Esc leaves.
  Read-only: links in text open, nothing is selected or moved. A small counter ("3 / 12") fades after a moment.
  Without frames the button is disabled and says why.
- **Frame order**: a frames panel (a side list of the board's frames, with their titles) to drag them into order, jump
  to one, and rename it. The order is a field of each frame (spec §4); new frames go last.
- **Templates**: "New board" offers a gallery: blank, the built-in ones (Brainstorm, Retrospective, Kanban, Weekly plan,
  Flowchart starter) and the user's own. "Save as template" on a board's menu. Templates are renamed and deleted from
  the gallery; editing one opens it as a board.
- **Thumbnail**: the board list shows each board's last picture (D1).
- Out of Q6: exporting to other formats (PPTX, Markdown), embedded fonts, selectable text in the PDF (D3), presenter
  notes, transitions, a laser pointer, sharing a public link, template categories and search, a picture rendered on the
  server.

## Board document

Stays **format version 1**; Q1-Q5 boards are valid Q6 boards. A frame gains `order` (a number; frames present by it,
then by `z` for ties). Boards without it present their frames by position: top to bottom, then left to right.

```json
{ "id": "…", "type": "frame", "x": 0, "y": 0, "w": 1600, "h": 900, "rotation": 0, "z": 1,
  "title": "Intro", "order": 1, "style": { "fill": "white" } }
```

## Backend

- **Tables** (new migrations, not editing applied ones): `wbd001_board` gains `kind` (`board` default, `template`)
  and the picture's `(storage_backend, storage_key)`, the version it shows and when it was taken; the picture's bytes
  go to Q5's `wbd004_file_blob`.
- **Templates**: built-in ones are JSON documents in the module's resources (one file each, with their names in en and
  pt-BR), checked by `BoardDocument.Check` in a test. Creating a board takes an optional template (built-in name or
  the user's template id) and copies its document; "save as template" copies a board into a new template.
- **REST**: `GET /api/v1.0/whiteboards/templates` (built-in and the user's), `POST …/boards` with `templateId`,
  `POST …/boards/{id}/save-as-template`; templates are renamed and deleted through the board endpoints. `PUT
  …/boards/{id}/picture` (PNG, at most 2048 px and 5 MB) and `GET …/boards/{id}/picture`. The board list carries
  `hasPicture`.
- `BoardDocument.Check`: a frame's `order`, when present, is a number.
- **MCP**: `whiteboards_get_board_picture` (board, optional frame) returns the picture as an image (a frame cut out
  of it by its box), with its version and the board's current one; without a picture it says to open the board in the
  web first. `whiteboards_list_templates`; `whiteboards_create_board` takes `templateId`; `whiteboards_list_boards`
  skips templates. Frames' `order` in `add_items` / `update_items`.
- Permissions: `whiteboards.templates.read/create/update/delete` (spec §8), under the `whiteboards` flag.
- Guide topic `whiteboards`: "Pictures" (what the picture is and when it is fresh) and "Templates".

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `registry.ts` | `ItemTypeDefinition` gains `toSvg(item, env)` (spec §5); stickies, shapes, connectors, frames, groups, images and pen strokes implement it. |
| `export/` | Pure parts and their callers: the region to export (board, frame, selection, with margin), PNG drawing into offscreen canvases in tiles, the SVG document from the items' `toSvg`, and the minimal PDF writer (D3: pages of JPEG images). |
| `present.ts` | The frames in presenting order, and the viewport that fits one frame to the screen. |
| `Engine.ts` | A read-only mode for present mode (no selection, no editing, link clicks still open); frame order changes as commands. |

### Web (`components/`, `pages/`)

- Board header: export menu and dialog, present button, frames panel toggle, "save as template".
- Present mode page (`pages/PresentPage.tsx` or an overlay on the board page) using the Fullscreen API.
- Frames panel with drag to reorder (the app's existing drag-and-drop, as in Projects' boards).
- "New board" dialog with the templates gallery; a templates view to rename and delete the user's.
- Taking and uploading the picture after saves (D1), and the thumbnail in the board list.
- i18n en and pt-BR for the new labels.

## Tests

- Backend unit: built-in templates pass `BoardDocument.Check`; creating from a template copies the document; save as
  template; a frame's `order`; picture size limits.
- Backend integration: create a board from a template through MCP; upload a picture over REST and read it, and a
  frame cut from it, through `whiteboards_get_board_picture`.
- Engine (Vitest): export region with margin for board, frame and selection; tiles cover the region; the SVG holds
  every item type and its text lines match the canvas layout; the PDF writer produces a file with one page per frame
  that parses (its xref offsets are right); presenting order (by `order`, then by position).

## Budgets (spec §6)

As before on `?bench=5000`; exports are not on the frame budget but are timed: the whole board to PNG at 1x and to
SVG, and a frame to PDF. Taking the picture after a save must not drop a frame while editing (it runs when the board
is idle). Numbers go to the project README under Measurements.

## Docs in Q6

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): export, present mode, templates, the picture, the new endpoints,
  tool and permissions in the quick facts.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets; the
user reviews before the commit.
