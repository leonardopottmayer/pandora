# Whiteboards 2 W1 — everyday basics: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md) (Q1–Q7). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** a free text item is placed with T and grows with its text; the basic library has the new shapes; an
item is locked and can no longer be moved, resized, edited or deleted in the web until unlocked; a shape's fill is
made translucent, its text set to the top or bottom and its font changed; a style is copied from one item and pasted
on others; a new sticky note shrinks its text to fit, and its size and proportion are picked from the style panel;
resizing shows the width and height; a frame is created from a preset size; a board gets a background color and an
initial view that it opens on; a connector's ends are swapped; every action has undo; an agent does all of it through
MCP; engine and backend tests pass; the budgets are met on the 5,000-item board and the numbers are in the project
README.

## Decisions (confirmed 2026-12-09)

| # | Question | Options | Decided |
|---|---|---|---|
| D1 | The free text item | **A** a new type `text`: no fill or border by default, a width the user sets, a height that follows its text. **B** a shape `basic.text` with fill and stroke `none`: no new type, but its height does not follow the text. | **A**: text that never overflows is the point of a text item; the height is computed like a connector's box is today. |
| D2 | What lock means | **A** a guard in the web only: `locked: true` on the item; the web cannot move, resize, rotate, edit, restyle or delete it (only select and unlock); MCP reads and sets `locked` and is not blocked by it. **B** MCP refuses to change a locked item too, unless the same call unlocks it. | **A**: the lock protects against slips of the mouse; an agent changes an item on purpose. |
| D3 | Sticky text that fits | **A** a new font size `auto`, the default for new sticky notes: the text shrinks from the "m" size down to 10 px to fit the note; s, m, l and xl still pin it. Existing notes keep their size. **B** every sticky note becomes auto, existing ones included. | **B**: every sticky note fits its text. A data migration sets `fontSize: "auto"` on every sticky note of every board and template already saved (a new migration, `wbd002` documents, version + 1); new notes, the web and MCP default to `auto`. A size picked afterwards still pins it. |
| D4 | Where the background and the initial view live | **A** in the document, a top-level `board` object (`{ "background": "<color>", "view": { "x", "y", "w", "h" } }`): one save, backups carry it, MCP edits it like items. **B** columns in `wbd001`. | **A**; the view is a board rectangle fitted to the screen on opening, so it works on any screen size. |
| D5 | Opacity | **A** `style.fillOpacity` (0.1 to 1): only the fill fades, text and border stay solid (Venn diagrams, highlight areas). **B** `style.opacity` for the whole item. | **A**: what translucent shapes are used for. |
| D6 | Fonts | **A** four: `sans` (the app's font, default), `serif`, `mono` (system fonts) and `hand` (an open-license handwriting font, self-hosted, its license recorded). **B** the app's font plus `mono` only. | **A**. |

## Scope of W1

- **Free text** (`type: "text"`, `engine/items/text/`, tool T): click places a 240-wide item in text editing; typing
  grows its height; every resize handle changes only the width (the height follows the text); the font size is the
  style panel's. Styles: fontSize, align,
  valign, font, color of the text through the rich text marks, an optional fill (default `none`). Connectable.
- **Basic shapes** (`shapes/basic.ts` and `shapes.json`): star, arrow-right, arrow-left, arrow-both, pentagon, hexagon,
  octagon, parallelogram, trapezoid, cylinder, cloud, cross, speech-bubble, brace-left, brace-right, chevron. Each
  with its outline, its hit test and its text box; anchors stay the box's side midpoints.
- **Lock** (D2): `locked: true`. A lock button on the selection toolbar and Ctrl+Shift+L; a locked item shows a small
  lock while selected; marquee selection skips locked items; a selection with locked items cannot be moved or deleted
  (the locked ones stay put, the others move); a locked frame or swimlane still accepts dropped items.
- **Fill opacity** (D5): a slider in the style panel for items with a fill; drawn with `globalAlpha` on the fill only;
  exported the same in PNG, SVG and PDF.
- **Vertical alignment**: `style.valign` `top`, `middle` (default, today's drawing) or `bottom`, for every type with
  text; three buttons beside the horizontal ones.
- **Fonts** (D6): `style.font`; the editor and the canvas use the same family; the handwriting font is loaded before
  the first draw of an item that uses it.
- **Copy and paste style**: Ctrl+Alt+C copies the selected item's `style`; Ctrl+Alt+V applies to each selected item
  the keys its type supports (one undo step). Kept in the tab's memory, not the system clipboard. Also in the item's
  context menu.
- **Sticky notes**: font size `auto` (D3), the default for every note, existing ones migrated; the fit is computed with the text layout and
  cached with it. Style panel: size S (160), M (200), L (280) and square or wide (3:2), keeping the center.
- **Sizes while resizing**: a label beside the selection with `w × h` in board units, rounded, while a resize lasts.
- **Frame presets**: the frame tool's popover offers custom (drag), A4, Letter, 16:9, 4:3, 1:1, phone (390×844),
  tablet (820×1180) and desktop (1440×900); a preset places a frame of that size at the click; the style panel of a
  frame can switch it to a preset size keeping its top-left corner.
- **Board background and initial view** (D4): the board menu gets "Background" (palette, `none` follows the theme) and
  "Set initial view" (the current viewport) / "Clear initial view". Opening a board fits the view when there is one,
  else the whole board as today. Exports keep their white or transparent background.
- **Swap ends**: a button on a selected connector swaps `from` and `to` (arrows stay where they are drawn, so the
  arrowheads swap too).

## Board document

- New item type `text` (D1): `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z`, `text`, `style`; `h` is stored as
  drawn and recomputed by the web when the text or width changes.
- New fields: `locked` (boolean, any placed item), `style.fillOpacity` (0.1–1), `style.valign` (top, middle, bottom),
  `style.font` (sans, serif, mono, hand), `style.fontSize` gains `auto` (every sticky note, D3) (and `xl`, already drawn, becomes known to the
  backend).
- New top-level object `board` (D4): `background` (a palette color, `#rrggbb` or `none`), `view` (`x`, `y`, `w`, `h`,
  w and h > 0) or absent.
- New shapes in the basic library (above).

## Backend

- `BoardDocument.Check`: `board`, when present, is an object with a valid `background` and `view`.
- `BoardItems`: the `text` type (add, update; `h` defaults from the font size); the new style fields and `locked`
  checked on add, update and whole-document saves; `fontSize` values s, m, l, xl, auto.
- `shapes.json`: the new basic shapes with their default sizes.
- Migration `whiteboards/…-update-wbd002-sticky-font-auto`: every item with `type` `sticky` in `wbd002.document` gets
  `style.fontSize = "auto"`, `version + 1` where something changed; down sets them back to `m`. New sticky notes
  (`BoardItems.Add`, built-in templates) default to `auto`.
- MCP: `_add_items` and `_update_items` take `type: "text"`, `locked`, `fillOpacity`, `valign`, `font`; new tool
  **`whiteboards_update_board_settings`** (`background`, `view`, each optional, `null` clears the view); `_get_board`
  returns `board` and each item's `locked`. Guide topic `whiteboards`: text items, lock, the new styles, the board
  settings.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `items/text/` | The `text` type: draw (optional fill, text from the top), hit test on its box, height from its text layout. |
| `items/sticky/` | `auto` font size: the largest size ≤ m that fits, down to 10 px, cached in the text layout. |
| `items/drawText.ts`, `textLayout.ts` | `valign`, `font` families in measuring and drawing. |
| `shapes/basic.ts` | The new shapes. |
| `registry.ts` | `StyleKey` gains `fillOpacity`, `valign`, `font`. |
| `Engine.ts` | Tool T; lock guards in move, resize, rotate, edit, restyle, delete and marquee; copy and paste style; sizes label state; swap ends; fitting the initial view on load. |
| `renderer.ts` | Fill opacity, the lock badge, the sizes label, the board background. |
| `export/` | Fill opacity and fonts in SVG; the board background is not exported. |

### Web (`components/`, `pages/`)

- Toolbar: T. Style panel: fill opacity, vertical alignment, font, sticky size and proportion, frame presets, swap
  ends, lock. Board menu: background, set and clear the initial view. Shortcuts dialog: T, Ctrl+Shift+L,
  Ctrl+Alt+C, Ctrl+Alt+V. i18n en and pt-BR.

## Tests

- Backend unit: the `board` object (good and bad), the `text` type, `locked`, `fillOpacity` bounds, `valign`, `font`,
  `fontSize: auto`, the new shapes in the catalog.
- Integration: MCP adds a text item and a locked shape, updates the board settings, reads them back.
- Engine (Vitest): text height follows the text; auto-fit picks a smaller size for long text and never below 10 px;
  lock blocks move, delete and edit but not unlock; paste style applies only supported keys, one undo step; swap ends;
  the initial view fits; each new shape's hit test; the catalog test still matches `shapes.json`.

## Budgets

The 5,000-item board with a fifth of the sticky notes on `auto` and a tenth of the shapes with fill opacity: open,
pan, zoom, drag and typing in an auto sticky note, numbers in the project README.

## Docs in W1

- The module docs: overview (text item, lock, styles, presets, board settings), data model (the `board` object and
  the new fields), API reference (the new tool), the guide topic.
- This project's README: W1 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `pnpm lint`, `pnpm test` and
`pnpm build` in client-web; the board checked in the browser (light and dark).
