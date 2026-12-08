# Whiteboards Q2 — rich text: contract

Repo G:\dev\pandora, branch `feat/whiteboards`. Spec: [spec.md](../spec.md) §3 (rich text), §4, §5 (text layout),
§6, §7 Q2. Builds on [Q1](q1-contract.md) as built (see its "As built" section). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md, client-web/DESIGN.md and
docs/modules/notes/en/blocks.md (the inline format reused here) first.

**Done when:** every item that holds text (sticky, shape) takes rich text: bold, italic, underline, strike, code,
link, color and highlight, bulleted and numbered lists, left/center/right alignment; what the editor shows and what
the canvas draws match line for line (no jump when the editor opens or closes); an agent writes and reads formatted
text through MCP; engine and backend tests pass; the §6 budgets are met on the 5,000-item board **with rich text**
and the numbers are in the project README.

## Decisions (confirmed 2026-12-08)

| # | Question | Decided |
|---|---|---|
| D1 | The text editor over the item | **TipTap**, already in the app for Notes, in a small setup of the board's own: only the blocks and marks the canvas draws. Notes' page editor is not embedded: it offers blocks the canvas cannot draw (tables, embeds, Agenda and Finances blocks), has a page's metrics, and would tie the board to the Notes module. |
| D2 | Lists in the stored text | **Nested, as in Notes**: a list item's sub-items go in its `children`. The board's text is an exact subset of Notes' block format. |
| D3 | How agents send and read formatted text | **The JSON of Notes' format**, the same an agent already writes for Notes pages (guide `notes-blocks`); a plain string still works and is read as unformatted text. |

## Scope of Q2

- Inline marks, the same names as Notes: `bold`, `italic`, `underline`, `strike`, `code`, `link` (`attrs.href`),
  `color` and `highlight` (`attrs.color`: a board palette name or `#rrggbb`). No `comment` mark.
- Blocks: `paragraph`, `bulleted`, `numbered`; a list item's sub-items go in its `children`, at most 3 levels deep.
  Consecutive `numbered` siblings count 1, 2, 3; any other block in between restarts the count.
- Item style: `align` (`left`, `center`, `right`; stickies and shapes default to `center`). Font size stays per item
  (S/M/L/XL from Q1). Vertical position stays centered.
- **Text color follows the fill:** text without a `color` mark is dark on a light fill and light on a dark one
  (the luminance of the fill the host resolves), in both themes. This fixes Q1's dark text on a black fill.
- Text that does not fit stops at the last whole line with `…`; the item does not grow (auto-size is not in Q2).
- Links on the canvas: hovering shows a pointer and the URL as a tooltip; **Ctrl/Cmd+click** opens it in a new tab
  through the host (`openLink`); a plain click still selects. Only `http:`, `https:` and `mailto:` links are kept.
- Out of Q2: the `text` item type (free text without a box), headings, checklists, mentions, text on connectors (Q3),
  auto-size, styling the text of many items at once from the style panel (marks are set inside the editor only).

## Board document

Stays **format version 1**: Q1 already stored paragraphs of unmarked runs, so every Q1 board is a valid Q2 board.

```json
{ "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 1,
  "style": { "fill": "yellow", "fontSize": "m", "align": "left" },
  "text": [
    { "type": "paragraph", "content": [
      { "text": "Launch " }, { "text": "plan", "marks": [{ "type": "bold" }] } ] },
    { "type": "bulleted", "content": [{ "text": "Docs" }], "children": [
      { "type": "bulleted", "content": [
        { "text": "API", "marks": [{ "type": "link", "attrs": { "href": "https://example.com" } }] } ] } ] }
  ] }
```

The same shape as Notes' blocks ([blocks.md](../../../modules/notes/en/blocks.md)), limited to these block types;
a block's `id` is optional (Notes' editor needs it, the board does not). Unknown block types are drawn as paragraphs;
unknown marks are kept and not drawn; both are saved back untouched.

## Backend

- `BoardDocument.Check` also checks the `text` of every item that has one: an array of objects with a string `type`
  and a `content` array of objects with a string `text`; `children` only on list items, at most 3 levels; marks
  objects with a string `type`; `link` with an `http:`/`https:`/`mailto:` href; `color`/`highlight` with a palette
  name or `#rrggbb`; at most 20,000 characters of text per item. A failure is 422 `Whiteboards.InvalidDocument`
  naming the item, as in Q1.
- `BoardText` (Domain/Documents, takes over `BoardItems.RichText`/`PlainText`): reads an MCP `text` value, either a
  string (plain text, one paragraph per line, as in Q1) or the JSON array, checked by the rules above; and the plain
  text of a value, list markers included, for `whiteboards_get_board`'s summary.
- MCP: `whiteboards_add_items` and `whiteboards_update_items` take `text` as a string or the JSON array, and `align`
  beside `fill`; `whiteboards_get_board` returns each item's `text` as the JSON array (the exact value) and `plainText`.
  Their descriptions say so in one sentence.
- Guide topic `whiteboards`: a "Text" section: the format is Notes' (guide `notes-blocks`, text and lists only), one
  example with a mark and a nested list, and that a string is plain text.

## Frontend

### Engine (`engine/`)

| Part | Does |
|---|---|
| `model.ts` | `TextBlock` (`paragraph` / `bulleted` / `numbered`, `children?`), `TextRun` with typed marks; `plainText` keeps working (lists with their markers). |
| `textLayout.ts` | Lays out runs with mixed fonts (bold, italic, code in a monospace font) into lines of **segments** (`text`, `x`, `width`, the run's marks) with word wrap across runs, list markers (`•`, `◦`, `▪` by depth; `1.`, `a.`, `i.` by depth) in a hanging indent, walking `children`, alignment, and the `…` cut. Cached per text array + width + font size + family + align. The same numbers (padding, line height, indent width, marker width) are exported for the editor. |
| `items/drawText.ts` | Draws the segments: color mark or the fill-based ink, highlight and code backgrounds, underline, strike and link lines. Under 4 px on screen nothing is drawn; in the far-out zoom, bars as in Q1. |
| `host.ts` | `openLink(href)`; colors `ink` and `inkOnDark` (the engine picks by the fill's luminance). |
| `Engine.ts` | `linkAt(point)` for hover and Ctrl/Cmd+click; `setText(id, text)` takes rich text (one undo step). |
| Cached drawing | Only if the budget fails with rich text: an item's text drawn once to an offscreen canvas per zoom level (spec §6). |

### Editor (`components/text/`)

- `RichTextEditor`: TipTap with only what Q2 stores (paragraph, bullet list, ordered list, list item, bold, italic,
  underline, strike, code, link, text color, highlight, text align); input rules give `- `, `1. `, `**x**` for free.
- `convert.ts`: board text ↔ ProseMirror JSON (both nest lists the same way), round-trip tested.
- Laid over the item exactly as in Q1 (rotation, zoom), with the font, line height, padding, list indent and
  alignment the engine uses; the canvas hides that item's text meanwhile.
- A small toolbar above the item while editing: B, I, U, S, code, link, text color, highlight, bulleted, numbered,
  alignment. Shortcuts: Ctrl/Cmd+B, I, U, Shift+S (strike), E (code), K (link), Shift+7 / Shift+8 (lists),
  Tab / Shift+Tab indent in a list, Esc or a click outside ends the edit. Typing a new key reflows in the same frame.
- The editor's own undo works while editing; ending the edit is one board undo step, as in Q1.
- Paste keeps the marks Q2 knows and drops the rest (images, tables, headings become paragraphs).
- The style panel gains alignment; the colors of the text are in the editor toolbar.

### Board generator

`generateBoard` gives a third of the items bold/italic/link runs and a list, so the budgets measure rich text.

## Tests

- Backend unit: text checks (bad href, bad color, nesting too deep, `children` on a paragraph, too long), a string
  read as plain text, plain text of nested lists.
- Backend integration: an MCP call writes formatted JSON, `get_board` reads the same JSON back; a document with a
  `javascript:` link is refused.
- Engine (Vitest): mixed-font wrapping, a word split across runs, markers and numbering by depth, alignment, the `…`
  cut, fill-based ink, `linkAt`.
- Editor: `convert.ts` round trips, including unknown marks and blocks kept.

## Budgets (spec §6)

As Q1, on `?bench=5000` with the rich-text generator: pan, zoom, drag and resize at 60 fps, opening under 1 s;
typing in an item shows each key in the same frame (measured on a sticky with 20 lines). Numbers go to the project
README under Measurements.

## Docs in Q2

- This contract ("As built" at the end if anything changes), the project README's step table and Measurements.
- `docs/modules/whiteboards` README (en, pt-BR): text in the quick facts.
- The `whiteboards` guide topic.

## Checks before the commit

Backend build and tests; frontend lint, typecheck and Vitest; the browser check of "done when" and the budgets; the
user reviews before the commit, as in Q1.

## As built

Differences from the plan above, found while building (2026-12-08):

- The web editor does not keep what it cannot show: when an item is edited in the web, unknown block types open as
  paragraphs and unknown marks are dropped (the editor test says so). The backend still stores them as sent.
- Lists are always laid out left-aligned, as in the HTML editor; `align` applies to paragraphs only. There is no
  per-paragraph alignment: `align` is one style field of the item.
- Ink follows the fill's luminance (`ink` on light fills, `inkOnDark` on dark ones); links use `link` / `linkOnDark`.
- Typing latency was not measured on its own: while editing, the text is the DOM editor, and the canvas redraws only
  when the edit ends.
