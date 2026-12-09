# Whiteboards Q5 — images, pen and minimap: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §4 (item types), §6, §7 Q5. Builds on
[Q1](q1-contract.md) to [Q4](q4-contract.md) as built (see their "As built" sections). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md, client-web/DESIGN.md and
[Notes' media library](../../../modules/notes/en/media-library.md) (the pattern images follow) first.

**Done when:** an image is added by the toolbar's upload button, by pasting it and by dragging a file onto the
board; it is moved, resized (keeping its proportions unless Shift is held), rotated, put in a frame, copied between
boards and deleted, each with undo, and reopens as it was; strokes are drawn with the pen and removed with the
eraser; the minimap shows the board and moves the view; an agent uploads a file over REST and puts it on a board
through MCP; engine and backend tests pass; the §6 budgets are met on the 5,000-item board **with images and pen
strokes** and the numbers are in the project README.

## Decisions (confirmed 2026-12-08)

| # | Question | Decided |
|---|---|---|
| D1 | Where the image bytes live | **In the Whiteboards module**, following Notes' pattern: a table of images and a blob table of its own through the shared `IFileStorage` (as Finances and Projects do), and Notes' ImageSharp processor moved to Shared so both modules use it. The module keeps depending on no other. |
| D2 | Who an image belongs to | **The user**: any of their boards can show it, so copying an image between boards (Q4) is just its id. Bytes are never deleted in Q5, not even with the board (`ponytail:` keeps unused bytes; a sweep of images no board shows comes when storage matters). |
| D3 | What the canvas loads | **A preview of at most 1024 px (WebP) made on upload, and the original only when the image is drawn bigger than the preview** on screen: a board far out holds many images in little memory. |
| D4 | What the eraser removes | **Whole strokes** it touches (as Miro): one command, simple undo. |

## Scope of Q5

- **Images** (`type: "image"`, `engine/items/image/`): a box showing an uploaded image, with rotation. PNG, JPEG, GIF
  (first frame) and WebP, at most 20 MB. Upload by the toolbar button (file picker, several files at once), by pasting
  an image (the Q4 paste handler takes image files before text) and by dropping files on the board. A new image is
  placed at the pointer (or the view's center), at its own size fit within 800 units, and joins a frame on drop (Q4
  D3). While uploading, a placeholder box shows the progress; a failed upload removes it with a message. Resizing
  keeps the proportions, Shift frees them. A missing or unreadable image draws as a grey box with an icon.
- **Pen** (`type: "pen"`, `engine/items/pen/`): freehand strokes. The pen tool (P) draws one item per stroke, color
  (palette or hex) and width (`s`, `m`, `l`); the points are smoothed while drawing and simplified when the stroke
  ends. A stroke is selected, moved, resized (its points scale), rotated, styled, grouped and copied like any item.
  The eraser tool (E) removes the strokes it touches (D4); it never touches other items.
- **Minimap**: a small view of the whole board in the bottom-right corner, items as small boxes in their fill colors,
  with the visible area as a rectangle; clicking or dragging on it moves the view. A button shows or hides it; the
  choice is kept in the browser. It redraws at most a few times a second, never in the pan's frame.
- Out of Q5: cropping, image filters or borders, animated GIFs, video and files other than images, image search,
  highlighter, pressure, partial erasing (D4), shape recognition, a minimap that zooms.

## Board document

Stays **format version 1**; Q1-Q4 boards are valid Q5 boards.

```json
{ "id": "…", "type": "image", "x": 0, "y": 0, "w": 640, "h": 480, "rotation": 0, "z": 12,
  "image": "0193…", "name": "diagram.png" }
{ "id": "…", "type": "pen", "x": 100, "y": 80, "w": 240, "h": 90, "rotation": 0, "z": 13,
  "points": [0, 0.5, 0.0412, 0.4633, "…"], "style": { "stroke": "blue", "strokeWidth": "m" } }
```

- `image` is the id of an image of the user (D2); `name` is its file name, shown to agents.
- `points` is a flat list `x0, y0, x1, y1, …` relative to the item's box, from 0 to 1 with at most 4 decimals, so
  resizing scales the stroke without touching them; at most 5,000 points a stroke.

## Backend

- **Tables** (new migrations, schema `whiteboards`): `wbd003_image` (id, user, the board it was uploaded to, name,
  content type, size, width, height, the original's and the preview's `(storage_backend, storage_key)`, created at)
  and `wbd004_file_blob` (bytes, through `AddPandoraDatabaseFileStorage`).
- **Images**: `IImageProcessor` and the ImageSharp implementation move from Notes to Shared (Notes uses them from
  there, unchanged). Upload reads the size upright (EXIF) and makes the WebP preview when the longer side is over 1024
  px; bytes the processor cannot decode are refused (`Whiteboards.UnsupportedImage`, 422).
- **REST**: `POST /api/v1.0/whiteboards/images` (multipart, one file; `boardId` to record where it came from) answers
  the image (id, name, width, height); `GET …/images/{id}` and `GET …/images/{id}/preview` serve the bytes to their
  owner with `Cache-Control: private, max-age=31536000, immutable`, like Notes. API keys work, so an agent with a shell
  uploads with `curl`.
- `BoardDocument.Check`: an `image` needs the box fields and an `image` id string; a `pen` needs the box fields and
  `points` (even count, 4 to 10,000 numbers between 0 and 1) and `stroke` / `strokeWidth` when present. Whether the
  image exists is not checked on save (a board still opens if an image is gone).
- MCP: `whiteboards_add_items` and `whiteboards_update_items` take `type: "image"` with `image` (an id from the
  upload) and a box (`w`/`h` default to the image's size fit within 800, keeping its proportions), and `type: "pen"`
  with `points` and the line style; `whiteboards_get_board` lists images with their `name` and pen strokes without
  their points (only how many). No new tool: uploading stays on REST (the decision of 2026-12-06 in the MCP track).
- Guide topic `whiteboards`: an "Images and pen" section: upload with `curl` and the API key, then `add_items` with the
  returned id.

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `host.ts` | `EngineHost` gains `image(id, size: 'preview' \| 'original')`: a promise of a drawable bitmap; the engine never fetches. |
| `images.ts` | The cache of decoded bitmaps: asks the host once per id and size, redraws when one arrives, picks the preview or the original by the size on screen (D3), and drops the least recently drawn beyond a budget (`ponytail:` a fixed 256 MB budget, measured by width × height × 4). |
| `items/image/` | The definition: draws the bitmap (or the placeholder or broken box), hit-tests its box, keeps proportions on resize. |
| `items/pen/` | The definition: draws the stroke as a smooth path, hit-tests near it (tolerance in screen pixels, as connectors), scales its points with the box. Pure helpers: smoothing, simplification (Ramer–Douglas–Peucker), points to and from the box. |
| `Engine.ts` | Pen and eraser tools (the stroke being drawn lives on the overlay until it ends); placing uploaded images (the page hands the engine the uploaded ids and the drop point); Shift on resize for images. |
| `minimap.ts` | Draws the board's items as boxes from the spatial index into a small canvas, throttled; turns a point on it into a board position. |
| `renderer.ts` | Images and strokes go through the scene like any item; at far zoom (`lod`) images draw their preview at small size, and strokes thinner than a pixel draw as their box's outline. |

### Web (`components/`, `pages/`)

- Toolbar: image (upload), pen and eraser tools; the pen's color and width in the style panel.
- The page uploads files (button, paste, drop) with the shared `apiClient`, shows the placeholder's progress, and
  implements `image()` through `lib/api/blob.ts` (as Notes' `useMediaUrls`), turning blobs into bitmaps.
- The minimap and its toggle button, in the bottom-right corner, beside the zoom.
- i18n en and pt-BR for the new labels and messages.

### Board generator

`generateBoard` adds a tenth of the items as images (in the bench the host answers with generated bitmaps, so no
upload is needed) and a tenth as pen strokes of 50 to 200 points, so the budgets measure both.

## Tests

- Backend unit: image and pen checks (box, id, points count and range, style); the upload's size and preview rules
  (small image, big image, EXIF rotation, not an image).
- Backend integration: upload an image over REST with an API key, add it to a board through MCP, read it back from
  `get_board`, and fetch its preview.
- Engine (Vitest): the bitmap cache (one request per id and size, preview or original by screen size, eviction beyond
  the budget); pen smoothing, simplification and points to and from the box; resizing a stroke scales it; hit-testing
  near a stroke; the eraser removes only the strokes it crosses, and undo brings them back; image resize keeps
  proportions unless Shift is held; the minimap's point to board position.

## Budgets (spec §6)

As Q1-Q4, on `?bench=5000` with connectors, frames, groups, images and pen strokes: pan, zoom, drag one and many
items, resize at 60 fps; drawing a stroke keeps up with the pointer; opening under 1 s (images may arrive after the
first frame). Numbers go to the project README under Measurements, with the memory taken by bitmaps after panning
the whole board.

## Docs in Q5

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): images, pen, the image endpoints and tables, and the minimap in the
  quick facts.
- `docs/modules/notes` (en, pt-BR) where it names the image processor's place.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets; the
user reviews before the commit.

## As built

- The host uploads (`EngineHost.uploadImage(file, onProgress)`): the engine handles paste and drop itself and asks the
  host, the same way it asks for bitmaps; the page's toolbar button calls `Engine.uploadImages`.
- The placeholder is a 400×300 box on the overlay, not an item, so an unfinished upload is never saved; the image item
  is added (one undo step, joining a frame on drop) when the upload answers.
- The pen's color and width sit in a small panel at the top left while the pen is picked (the style panel without its
  order and delete buttons); a selected stroke uses the normal style panel.
- Pen widths are 2, 4 and 8 units, wider than connectors' (1.5, 2.5, 4).
- `whiteboards_get_board` returns `image`, `name` and `pointCount` as new nullable fields of each item.
- Side handles stretch an image; corner handles keep its proportions unless Shift is held.
- The minimap sits above the toggle button in the bottom-right corner (the zoom is in the top bar).
- Migrations are `20261216120010` and `…011`: `…003` was taken by Admin's whiteboards permission seed.
- Not checked in the browser: dragging a file from the desktop (covered by the same code as paste), the real OS
  clipboard, and pasting an image copied from another board (its id travels in the item JSON, D2).
