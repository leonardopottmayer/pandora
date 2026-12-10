# Whiteboards 2

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** done (W1 to W6, W8 and W9 built; W7 skipped). Started 2026-12-09.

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
| W3 | Mind maps that work (`Tab` child, `Enter` sibling, automatic layouts, collapse with a count, branch colors) and the same tree layout for org charts and work breakdowns; MCP "add child" | built |
| W4 | System design: open-license general icons and technology logos, data flow, value stream and AI-agent shape libraries, templates for the missing diagram kinds | built |
| W5 | Big boards: find (Ctrl F), links to an item and between items, layers (hide, lock), the board as a list, board backup (export and import the JSON) | built |
| W6 | Structured items: code block with highlighting, grid, flip card | built |
| W7 | Live Pandora items on a board (a Notes page, an Agenda task, a Projects item), through the web host only | skipped |
| W8 | Version history of a board | built |
| W9 | Stable docs | built |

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

W3, 2026-12-09, the same pane, `?bench=5000` now also with a 500-node mind map right of the grid (a root, 8 topics,
64 subtopics, 427 leaves), dark theme; frame cost timed by script as the time from the frame's start to the end of
its drawing (median / p95):

| What | W3 |
|---|---|
| Opening | 19-28 ms |
| Pan, whole board (5%) | 16.5 / 36.5 ms |
| Zoom, whole board | 11.5 / 25.7 ms |
| Dragging the mind map's root (25%, its 499 nodes follow) | 13.1 / 26.1 ms a frame; the drop, with the layout, 40 ms |
| Tab on the root (add a child, lay out 500 nodes, draw) | 39-56 ms |

Pan and zoom are in line with W2 (the p95 a little higher, one run); a tree change costs one layout of its tree,
well under a tenth of a second at 500 nodes.

W4, 2026-12-09, the same pane, `?bench=5000` now also with 300 icons under the grid (half Lucide icons, half
logos, a third with a label), dark theme, same script (median / p95):

| What | W4 |
|---|---|
| Opening | 19-27 ms |
| Pan, whole board (5%) | 19.0 / 32.0 ms |
| Zoom, whole board | 12.9 / 21.3 ms |
| Pan over the icons (50%) | 0.7 / 10.5 ms |
| Icon sets (production build) | Lucide 358 KB, 97 KB gzipped (2,181 icons); logos 366 KB, 148 KB gzipped (333) |
| Loading both sets (dev server, cached) | about 3 ms; on first use the panel shows a loading state |
| Searching both sets | 0.1-0.3 ms a keystroke |

In line with W3 (one run each); the icons cost nothing visible, and a board without icons loads neither set.

W5, 2026-12-09, the same pane, `?bench=5000` now with every other grid item on a second layer (shown) and one in fifty
linking to the next: 7,777 items in all, light theme, whole board in view (5%), same script (median / p95):

| What | W5 |
|---|---|
| Pan, whole board (5%) | 10.7 / 13.2 ms |
| Zoom, whole board | 9.8 / 10.7 ms |
| Find, a keystroke (`s` … `zzz`) | 4.3-6.6 ms |
| Reading order of the whole board | 2.8 ms |
| List panel, click to rows on screen | 108 ms |
| List panel, scrolling 400 px | 22.6 / 35.1 ms for two animation frames |
| Hiding the half layer (to the next frame) | 31 ms |
| Pan / zoom with half the items hidden | 4.4 / 5.2 ms, 4.3 / 4.9 ms |
| Board file of the bench board (no images) | 3.25 MB; written in 8 ms, read in 7 ms |

All inside the budgets (find under 30 ms, list under 200 ms). The import's upload and save were not timed on the bench
board, which is never saved; on a 21-item board, export and import each took well under a second.

W6, 2026-12-09, the same pane, `?bench=5000` now also with 200 code blocks of 20 to 60 lines (five languages, a
quarter with line numbers), 50 grids of 10 × 5 and 200 flip cards (half turned) under the icons: 8,227 items in all,
dark theme. Timed with `render()` called in a loop rather than per animation frame (median / p95):

| What | W6 |
|---|---|
| Pan, whole board (5%), three runs | 10.9 / 28.8, 10.6 / 37.1, 8.7 / 42.5 ms |
| Zoom, whole board, two runs | 7.3 / 28.4, 7.3 / 40.4 ms |
| First frame at 100% over code blocks (coloring included) | 2.5 ms |
| Pan / zoom at 100% over code blocks | 0.3 / 6.1 ms, 0.2 / 0.6 ms |
| Coloring all 200 code blocks at once (cold / cached) | 77 ms / 0.2 ms |
| Typing in a grid cell (write, fit the rows, draw) | 2.0 / 3.2 ms |
| highlight.js (production build) | 22 chunks (core and 21 grammars), 104 KB, 44 KB gzipped, loaded on the first code block |

The medians match W5's; the p95 is noisier in this loop (garbage collection lands inside it) and was not compared on
the same loop before W6. Code blocks color as they come into view, a block at a time, so the 77 ms never runs at once.

W8, 2026-12-10, the same pane and local API, the W6 bench document (8,227 items, 4.0 MB of JSON) saved into a real
board, since the bench board itself is never saved. Times are the browser's round trip, upload included (median of 5
to 7 runs); a version was made due by moving the board's versions 11 minutes back between saves:

| What | W8 |
|---|---|
| Save, no version kept | 321 ms |
| Save that first keeps the previous document | 446 ms |
| One version in the database (`pg_column_size`) | 1.07 MB (the 4.0 MB compressed) |
| Listing the history | 8 ms |
| Reading one version | 102 ms |
| Opening a version in preview (read, build the engine, first frame) | 251 ms |

The copy costs about 125 ms per kept version, at most once every 10 minutes of editing; the 100 unnamed versions
kept cap such a board's history near 107 MB.

## Outcome

W1–W6 and W8 built and documented in the [module docs](../../modules/whiteboards/README.md): free text, more basic
shapes, lock and fonts; quick add, hand-bent connectors and line jumps; mind maps and trees by keyboard; icons, logos and
three more libraries with seven templates; find, the list, links, layers and the board file; code blocks, grids and
flip cards; and a version history with a read-only preview and restore. MCP grew to 18 tools, every step inside the
fluidity budget on the 5,000-item board. W7 (live Pandora items on a board) was skipped; what stays out is in the
[backlog](backlog.md#out).
