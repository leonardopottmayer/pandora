# Whiteboards 2 W6 — structured items: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1–W5 and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** a code block shows code with syntax colors in the board's light and dark themes, and is typed in place;
a grid holds a title and a table of cells that are typed in place, with rows and columns added, removed and resized;
a flip card has two sides and a button that turns it; find, the list, export and present mode handle all three; agents
add and change them through MCP; engine and backend tests pass; the budgets are met on the 5,000-item board and the
numbers are in the project README.

**Correction to the backlog:** it said the code block would reuse Notes' highlighting. Notes has none: its code block
is plain text (Tiptap's own), and no highlighting library is installed. D1 decides where the colors come from.

## Decisions (confirmed 2026-12-09: A for all)

| # | Question | Options | Recommended |
|---|---|---|---|
| D1 | Syntax colors | **A** `highlight.js` (core only, BSD-3), with about 20 languages registered one by one, in its own chunk loaded the first time a board has a code block; its tokens are drawn on the canvas in our own colors for light and dark. **B** our own small tokenizer (keywords, strings, comments, numbers) for the same languages: no dependency, but weaker on edge cases (nested strings, regex, heredocs). **C** A, and Notes' code block gets the same colors through `lowlight` (Tiptap's code block with highlighting). | **A**: a tested tokenizer for little code; Notes can take it later in its own step, C grows W6 into another module. |
| D2 | Typing code | **A** a plain `textarea` over the block while editing (monospace, `Tab` puts 2 spaces, `Shift+Tab` takes them off, `Esc` ends); colors come back when editing ends. **B** CodeMirror 6 over the block: colors while typing, brackets, but a big new dependency for a box on a board. | **A**: code on a board is short and pasted more than typed. |
| D3 | Grid | **A** a `grid` item: a title, then rows × columns of cells; each cell is rich text like a sticky (the board's text editor, opened on the cell); column widths are set by dragging the lines, row heights grow to fit the text; `Tab` / `Shift+Tab` and `Enter` move between cells while editing; the first row can be a header. **B** A with plain-text cells (no bold, colors or links). **C** no new type: a "Grid" template of a frame with shapes in rows. | **A**: the text editor and `drawText` are already there; a cell is a small text box. |
| D4 | Flip card | **A** a `card` item: the front is its `text`, the back a new `back` field (rich text too), `flipped` saved in the document; a small turn button at the bottom right flips it with a short animation; find and the list read both sides; export and present mode draw the side shown. **B** A with `flipped` not saved: every card opens on its front. **C** each side holds items (two groups) instead of text. | **A**: what the board shows after a reload is what was left; C is a container with a second hidden page, a much bigger step. |
| D5 | MCP | **A** no new tool: `_add_items` and `_update_items` take `code` and `language`, `cells`, `columns`, `header`, `back` and `flipped`; `_get_board` returns them; the guide topic shows one of each. **B** A plus `whiteboards_set_cells` to change some cells of a grid without sending them all. | **A**: a grid is small enough to send whole; a tool for cells can come when an agent needs it. |

## Scope of W6

- **Code block** (`code` type): a monospace box with a language chip at the top right (a picker from the style
  panel) and optional line numbers; the height follows the number of lines, long lines are cut at the right edge
  (no wrap), with a fade. The style panel: language, line numbers, theme (follows the board, or always dark).
  Pasting text on the board while nothing is being edited and the text looks like code (several lines, indented)
  still makes a text item, as today: a code block is made from the toolbar or by turning a text item into one.
  At low zoom each line is drawn as a bar in its main color. The tokens of a block are worked out once per change of
  its code or language and kept in a cache.
- **Grid** (`grid` type): the toolbar makes a 3 × 3 grid with a header row; while one cell is being edited, a small
  bar on the grid adds a row or a column after it, or removes it; at most 50 rows and 20 columns. Selecting the grid
  and dragging a column line resizes it; row heights are worked out from the text. Cells take the board's fill
  colors (one per cell, from the style panel while the cell is being edited). Connectors attach to the grid as a
  whole, like any item.
- **Flip card** (`card` type): the size of a sticky, its own fill per side; the turn button shows when the card is
  bigger than the button. Double-click edits the side shown. Turning is not an undo step (like collapsing in W3).
- All three: copy, paste and duplicate; find (W5) looks into the code, every cell and both sides, and a match on the
  back of a card turns it; the list (W5) shows the first line of code, the grid's title, the card's front; SVG, PNG
  and PDF export draw them; locked and hidden layers apply.
- Not in W6: running code, code folding, formulas or sorting in a grid, merged cells, a grid fed from a database
  (Databases module), cards that hold items, a deck of cards.

## Board document

- `code` item: `code` (string, up to 20,000 characters), `language` (one of the registered ids, or `plaintext`),
  `style.lineNumbers` (bool), `style.codeTheme` (`board` or `dark`).
- `grid` item: `title` (string, optional), `cells` (rows of cells; a cell is `{ text, fill? }`, `text` the rich
  text used by stickies), `columns` (column widths in board units), `header` (bool). Row heights are not stored.
- `card` item: `text` (front), `back` (rich text), `flipped` (bool), `style.fill` and `style.backFill`.
- Languages: plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown,
  php, python, ruby, rust, sql, swift, typescript, yaml.

## Backend

- `BoardItems`: the three types checked on add and update (code length and language, grid size and that every row
  has as many cells as there are columns, card `back` like `text`); on whole-document saves only the sizes are
  checked, and unknown fields are kept, as everywhere.
- The plain text of items (used where the backend reads text, e.g. `_get_board`'s summary) covers code, cells and
  both sides of a card.
- MCP as in D5. Guide topic `whiteboards`: structured items.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `items/code/` (new) | The `code` type: layout, line numbers, the token cache, drawing. |
| `items/grid/` (new) | The `grid` type: column and row layout, drawing, the cell under a point. |
| `items/card/` (new) | The `card` type: sides, the turn button and its animation. |
| `highlight.ts` (new) | Loads `highlight.js` lazily, turns code into colored tokens, the light and dark colors. |
| `order.ts` | Find and the list read the new fields; a match on a card's back turns it. |
| `Engine.ts` | Editing a cell (which cell, moving with `Tab` and `Enter`), resizing a column. |

### Web (`components/`)

- The code editor (`textarea` overlay), the board's text editor opened on a grid cell or a card side, the grid's
  row and column bar, the style panel's fields (language, line numbers, code theme, back fill, header row), the
  three toolbar entries.
- i18n en and pt-BR.

## Tests

- Backend unit: the checks of each type (sizes, languages, ragged rows), plain text of each, MCP sets and reads them.
- Integration: MCP adds one of each and reads them back.
- Engine (Vitest): tokens and their cache, code block height from lines, grid layout (row heights from text, column
  resize, cell under a point, adding and removing rows and columns with undo), `Tab` / `Enter` between cells, card
  turn and the button's hit area, find into code, cells and a card's back, export of each.

## Budgets

The bench board gains 200 code blocks of 20–60 lines, 50 grids of 10 × 5 and 200 cards. On it: pan and zoom with the
whole board in view and at 100% over code blocks; the first coloring of all code blocks (in the background, the board
usable meanwhile); typing in a grid cell. The size of the `highlight.js` chunk. Numbers in the project README.

## Docs in W6

- The module docs: overview (code block, grid, flip card), data model (the three types), API reference (MCP fields),
  the guide topic; `highlight.js` and its license where the other open-license sets are listed.
- This project's README and backlog: W6 built, with its measurements; the backlog line on Notes' highlighting fixed.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `npm run lint`, `npm test` and
`npm run build` in client-web; the board checked in the browser (light and dark).

## Built differently

- **Columns are stored as proportions**, not board units, so resizing the grid keeps them; a dragged column line is
  saved in rounded units, which are proportions too.
- **Rows and columns are added and removed from the style panel**, after or at the picked cell (a click on a selected
  grid picks one), not from a bar on the grid; with no cell picked they go at the end. The cell fill sits there too:
  the panel is hidden while a cell is being typed in.
- **The grid's title is a plain string**, edited through a text slot like a cell.
- **Turning a card is an undo step**, like collapsing a branch in W3; find turning a card over is one too.
- **While editing, code shows no line numbers and no colors:** the editor is a plain `textarea` over the block.
- **The registry got generic hooks** (`fitHeight`, `sections` with a text fit, `slotText`/`withSlotText`, `divider`,
  `button`) instead of type checks in the engine; the swimlane's lane divider moved onto `divider`.
