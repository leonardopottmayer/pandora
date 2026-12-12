# Whiteboards: charts

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11) on `feat/whiteboards-rebuild`.

Charts on a board: columns, bars, lines, areas, pies and donuts drawn from numbers the user types or pastes. One
`chart` item holds the data and the board draws it, so switching from bars to a line keeps the numbers.

## Decisions (2026-12-11)

| # | Question | Decision |
|---|---|---|
| D1 | Which charts? | Column and bar (grouped or stacked), line and area, pie and donut. Scatter and radar left out. |
| D2 | How are they stored? | One `chart` item with its `kind`; the style bar switches kinds without losing the data. |
| D3 | How does data get in? | A categories × series grid in the side panel; pasting from a spreadsheet (tab-separated) fills it. |
| D4 | Data from other modules? | No: the chart keeps its own numbers. Linking to Finances waits until it is missed. |

## Item format

```json
{ "type": "chart", "data": {
  "kind": "column", "stacked": false, "title": "Revenue by quarter",
  "categories": ["Q1", "Q2", "Q3", "Q4"],
  "series": [{ "id": "a", "name": "2025", "values": [12, 15, 9, 18], "color": "blue" },
             { "id": "b", "name": "2026", "values": [14, 17, null, 21] }],
  "legend": true, "labels": false,
  "style": { "fontSize": "m", "font": "sans" } } }
```

- `kind`: `column` (vertical bars), `bar` (horizontal bars), `line`, `area`, `pie` or `donut`. `stacked` applies to
  `column`, `bar` and `area`.
- `categories`: 1 to 50 names, plain text up to 100 characters.
- `series`: 1 to 10, each `{ id, name, values, color? }`. `values` has one number (or `null`, a gap) per category.
  `color` is a palette name or `#rrggbb`; without it the series takes the next palette color.
- A pie or donut draws the first series, one slice per category; negative values are left out.
- `legend` (default true) shows the series (or the slices); `labels` (default false) writes each value.
- `title` is optional plain text up to 200 characters, edited on the board.

## Steps

| Step | What |
|---|---|
| C1 | Backend: the `chart` type and its checks; tests; MCP guide. |
| C2 | Canvas: the drawing (axes, grid, legend), the toolbar tool, the title edited in place, kind switch on the style bar. |
| C3 | Panel: the grid of categories × series, colors, stacked/legend/labels, paste from a spreadsheet. |
| C4 | A chart template in the `basic` pack, the stable docs and the browser check. |

## Outcome

C1–C4 built. Numbers typed or pasted read either way: "1.234,5" and "1,234.5" are both 1234.5, and "1.500" is 1500.
The template is "Charts" in the `basic` pack (column, line and donut). Docs changed:
[overview](../../modules/whiteboards/en/overview.md#item-types), [data model](../../modules/whiteboards/en/data-model.md),
[implementation status](../../modules/whiteboards/en/implementation-status.md).
