# Whiteboards 2

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** in progress (W1 and W2 built). Started 2026-12-09.

## Goal

Make the [Whiteboards](../../modules/whiteboards/README.md) module faster to draw with and better for diagrams, after
[Whiteboards](../2026-12-06-whiteboards/README.md) (Q1–Q7). The list came from a survey of what the paid whiteboards
offer; each feature is designed and built our own way.

## Decisions

- **Same rules as the first project**: each step starts with its contract in `contracts/`, ships its MCP tools,
  and keeps the fluidity budget (60 fps on a 5,000-item board, opening under 1 s).
- **Ideas only, our own design.** No other product's icons, drawings, template content, names or look; icon and logo
  packs come from sources with open licenses, each recorded with its license.
- **Records with table / kanban / timeline views are out**: that is the job of Projects and the planned Databases
  module; a board may show their data one day, never hold its own.
- Still out: real-time collaboration, comments, voting, AI-generated diagrams, diagrams from code.
- **One PR at the end** (decided 2026-12-09), like the first project: a commit per step on `feat/whiteboards-2`, a
  merge-commit PR when every step is done. `feat/whiteboards` (Q1–Q7) goes into `dev` first.
- The full inventory (what the board has, what is missing, what stays out, with sizes) is in [backlog.md](backlog.md).

## Steps

| Step | What | State |
|---|---|---|
| W1 | Everyday basics: a free text item, more basic shapes, lock, opacity, vertical text alignment, font family, copy and paste style, sticky text that shrinks to fit and sticky sizes, sizes while resizing, frame presets, board background and initial view, swapping a connector's ends | built |
| W2 | Faster connecting: quick add from an item's sides (a click makes a connected copy), bending a connector by hand (`waypoints`), line jumps where connectors cross | built |
| W3 | Mind maps that work (`Tab` child, `Enter` sibling, automatic layouts, collapse with a count, branch colors) and the same tree layout for org charts and work breakdowns; MCP "add child" | planned |
| W4 | System design: open-license general icons and technology logos, data flow, value stream and AI-agent shape libraries, templates for the missing diagram kinds | planned |
| W5 | Big boards: find (Ctrl F), links to an item and between items, layers (hide, lock), the board as a list, board backup (export and import the JSON) | planned |
| W6 | Structured items: code block with highlighting, grid, flip card | planned |
| W7 | Live Pandora items on a board (a Notes page, an Agenda task, a Projects item), through the web host only | planned |
| W8 | Version history of a board | planned |
| W9 | Stable docs | planned |

## Measurements

W1, 2026-12-09, Chrome in the desktop app's browser pane, `?bench=5000` with a fifth of the sticky notes on `auto` and
a tenth of the shapes at half opacity, dark theme, whole board in view (5% zoom), timed per frame by script (median /
p95). The same script on the code before W1, the same day, gave pan 15.0 / 26.6 ms and zoom 12.2 / 15.8 ms: the
machine was slower than for the Q1 numbers, and W1 costs about nothing on top.

| What | Result |
|---|---|
| Opening | 16-26 ms |
| Pan | 15.7 / 28.4 ms (again: 14.9 / 23.6 ms) |
| Zoom | 11.7 / 18.5 ms |
| Dragging what is under the center | 11.0 / 17.0 ms |
| Typing in an `auto` sticky note | not timed apart: the HTML editor takes the keys; the fit runs once, when editing ends |

W2, 2026-12-09, the same pane and script, `?bench=5000` now also with line jumps on and a tenth of the connectors
bent down past the next row; the code before W2 measured right before, the same way (median / p95):

| What | W2 | Before W2 |
|---|---|---|
| Opening | 16-24 ms | — |
| Pan, whole board (5%, cheap drawing, no jumps) | 15.6 / 27.6 ms | 15.8 / 28.6 ms |
| Zoom, whole board | 12.4 / 19.1 ms | 10.9 / 18.1 ms |
| Pan at 41% (connectors drawn in full, jumps looked for) | 9.9 / 16.4 ms | 10.2 / 16.4 ms |
| Dragging the whole board (Ctrl+A, then drag) | 70.9 / 88.1 ms | 67.5 / 80.1 ms |

W2 costs about nothing. The W1 drag row (11.0 / 17.0 ms) could not be reproduced with this script: dragging every
item takes about 70 ms a frame with or without W2.

## Outcome

Filled when done.
