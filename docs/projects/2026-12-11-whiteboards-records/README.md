# Whiteboards: records with views (W4)

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11).

The fourth wave of [Miro parity](../2026-12-11-whiteboards-miro-parity/README.md): a set of records with typed fields
that the board shows as a table, a kanban, a timeline (Gantt) or a 2×2 matrix. Planning on the board without
leaving it.

## Decisions (2026-12-11)

| # | Question | Decision |
|---|---|---|
| D1 | How do data and views live on the board? | One `records` item holds the fields, the records and its current `view`; the style bar switches views without losing data, like a chart's kind. One view at a time. |
| D2 | Which field types? | Text, number, select (options with colors), tags (several options), date, checkbox. No person type: Pandora has one user; a select covers it. |
| D3 | How far does the timeline go? | Bars from a start and an end date, a milestone when there is only a start, a day/week/month axis, optional rows grouped by a select. No dependencies. |
| D4 | Where is it edited? | A side panel edits fields, records and view settings, and fills records from rows pasted from a spreadsheet. On the board, the selected item's cards move between kanban columns, its bars move and stretch on the timeline, and its points move on the matrix. |

## Item format

```json
{ "type": "records", "data": {
  "title": "Launch plan",
  "view": "kanban",
  "fields": [
    { "id": "name", "name": "Task", "type": "text" },
    { "id": "status", "name": "Status", "type": "select",
      "options": [{ "id": "todo", "name": "To do", "color": "gray" }, { "id": "done", "name": "Done", "color": "green" }] },
    { "id": "start", "name": "Start", "type": "date" },
    { "id": "end", "name": "End", "type": "date" },
    { "id": "effort", "name": "Effort", "type": "number" },
    { "id": "labels", "name": "Labels", "type": "tags", "options": [{ "id": "web", "name": "Web" }] },
    { "id": "ok", "name": "Checked", "type": "checkbox" }
  ],
  "records": [{ "id": "r1", "values": { "name": "Write the spec", "status": "todo", "start": "2026-12-14", "labels": ["web"] } }],
  "kanban": { "group": "status" },
  "timeline": { "start": "start", "end": "end", "group": "status", "scale": "week" },
  "matrix": { "x": "effort", "y": "impact", "max": 10, "labels": ["Quick wins", "Big bets", "Fill-ins", "Time sinks"] },
  "style": { "fontSize": "s", "font": "sans" } } }
```

- `view`: `table`, `kanban`, `timeline` or `matrix`.
- `fields`: 1 to 20. The first is a `text` field: the record's name, shown on cards, bars and points. Ids are 1 to 40
  letters, digits, `-` or `_`, unique; names up to 100 characters.
- `options` (only `select` and `tags`): 1 to 30, each `{ id, name, color? }`; `color` is a palette name or `#rrggbb`.
- `records`: up to 500, each `{ id, values }`. `values` maps a field id to its value; a missing key is an empty value.
  Text up to 1,000 characters; a number; a select's option id; a list of tag option ids; a date `YYYY-MM-DD`;
  `true`/`false`.
- View settings are optional; a view without them uses the first field of the type it needs.
  - `kanban.group`: a select field. Columns follow its options, plus "No value" when a record has none.
  - `timeline.start` and `timeline.end`: date fields; `timeline.group`: a select field; `timeline.scale`: `day`,
    `week` or `month`.
  - `matrix.x` and `matrix.y`: number fields; `matrix.max`: both axes go from 0 to it (default 10); `matrix.labels`:
    four quadrant names (top left, top right, bottom left, bottom right), up to 100 characters each.
- `title` is optional plain text up to 200 characters, edited on the board.

## Steps

| Step | What |
|---|---|
| R1 | Backend: the `records` type and its checks; tests; MCP guide. |
| R2 | Canvas: the four views drawn, the height following the content (the matrix keeps its box), the toolbar tool, the title edited in place, the view switch on the style bar. |
| R3 | Drags on the selected item: cards between kanban columns, bars and their ends on the timeline, points on the matrix. |
| R4 | Panel: fields (name, type, options), records, view settings, paste from a spreadsheet. |
| R5 | Templates (task kanban and roadmap timeline in `agile`, priority matrix in `strategy`), the stable docs and the browser check. |

## Outcome

- Backend: the `records` item type with its checks; `agile` and `strategy` revised with the task tracker, roadmap
  timeline and priority matrix templates. 22 system packs, 93 system templates.
- Web: `engine/items/records.ts` (the four views, their drags, the edit and paste helpers), `RecordsPanel.tsx`, the
  toolbar tool and the view switch in the style bar. The engine's in-item drag hook now passes where the drag began and
  can be limited to the selected item.
- Tests: 16 backend cases; a web test for the card, bar and point drags, paste and field type changes.
- Checked in the browser: the item placed from the toolbar and saved; all four views; a card dragged to another
  column, a bar moved; the side panel and a paste that added a date field and a select option; the three templates;
  SVG export of every view. Not checked: the light theme, and a real paste from a spreadsheet app (the paste event was
  simulated).
