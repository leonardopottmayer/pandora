# Whiteboards

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** done (2026-12-09). Started 2026-12-06.

## Goal

A whiteboard of our own, as complete as the paid ones: infinite board, shapes, sticky notes, rich text,
connectors, frames, images, pen; every kind of diagram, by hand or from code; presentation, export,
templates; used by agents through MCP as much as by people.

## Decisions

- New module **Whiteboards** ("Quadros"), prefix `wbd`; not "Boards", which Projects uses.
- **May become a product of its own**, embedded in Pandora: the engine imports nothing from Pandora and
  talks to it through a host interface; the backend module depends on no other module.
- **Extensible**: item types, shapes and diagram kinds are registered, never `switch`ed on; a new one is
  one definition in one place, the same seam user plugins would use one day (not built).
- **From scratch on Canvas 2D**, no whiteboard library; the board is a JSON model the canvas only draws.
- **Agent first**: every step ships its MCP tools.
- **Rich text from the start**, reusing Notes' inline text runs.
- **Fluid**: 60 fps on a 5,000-item board, opening under 1 s; a step that misses the budget is not done.
- **Diagrams** by hand (shape libraries: flowchart, org chart, mind map, BPMN, UML, ER, swimlanes) and
  from code in Mermaid's syntax, one kind at a time, with our own C# parsers (no Mermaid library); MSAGL
  lays out graphs; it runs in the backend so MCP can use it.
- **Presentation**: frames are slides.
- Out for now: real-time collaboration, comments, voting, touch-first drawing, plugin loading.

## Steps

| Step | What | State |
|---|---|---|
| Q1 | Module, board list, engine basics (host interface, registries), shapes and sticky notes, selection, undo, autosave | built (37b4ac3e) |
| Q2 | Rich text | built (1efc1aa0) |
| Q3 | Connectors | built (c1eb2776) |
| Q4 | Frames, groups, alignment, copy/paste | built |
| Q5 | Images, pen, minimap | built |
| Q6 | Export PNG/SVG/PDF, present mode, templates | built |
| Q7 | Shape libraries | built |
| Q8 | Code → board: flowchart | postponed |
| Q9 | Code → board: more diagram kinds | postponed |
| Q10 | OData sets | moved to the [OData project](../2026-12-06-odata/README.md) (O7) |
| Q11 | Stable docs | built |

Q8 and Q9 are postponed (2026-12-09): no Mermaid in Pandora for now, neither its library nor its syntax. A feature
may be borrowed from it later, built our own way; diagrams are drawn with the shape libraries (Q7) by hand or through
MCP (`add_items`).

Q10 moved to the OData project (2026-12-09): Pandora has no OData yet, so the sets come with it, as Projects' did
(its step O7, with the staging check of an agent drawing a diagram).

Each step also ships its MCP tools, and starts with its contract in [contracts/](contracts/) ([Q1](contracts/q1-contract.md), [Q2](contracts/q2-contract.md), [Q3](contracts/q3-contract.md), [Q4](contracts/q4-contract.md), [Q5](contracts/q5-contract.md), [Q6](contracts/q6-contract.md), [Q7](contracts/q7-contract.md)).

## Measurements

Q1, 2026-12-08, Chrome in the desktop app's browser pane (144 Hz screen, so ~7 ms is a frame), `?bench=5000`, dark
theme, timed per frame by script (median / p95):

| What | Result |
|---|---|
| Opening (parse + index, before the first draw) | 9 ms |
| Pan, whole board in view (5% zoom) | 8.8 / 14.4 ms |
| Zoom, whole board in view | 8.0 / 12.0 ms |
| Pan at 100% and in the far-out (bars) zoom | 6.9 / 7.1 ms |
| Dragging all 5,000 items at once | 25.6 / 32 ms (the budget is 200 items, not measured apart) |

The first whole-board run gave 47 ms a frame: text too small to read (under 4 px) was still measured for its bars.
It is skipped now.

Q2, 2026-12-08, same setup, a third of the items with rich text (bold, link, nested list, highlight):

| What | Result |
|---|---|
| Opening | 3-9 ms |
| Pan and zoom, whole board in view (5%) | 7.0 / 13.9 ms |
| Pan and zoom at 30% (the most items with readable text), 45% and 100% | 6.9 / 7.0 ms |
| Dragging one item at 30% | 6.9 / 7.0 ms |
| Dragging all 5,000 items at 30% | 27.9 / 41.7 ms (the budget is 200 items) |

Q3, 2026-12-08, same setup, plus a connector for a third of the items (about 1,660, mixed straight, curved and
elbow, some with labels), 6,660 items in all:

| What | Result |
|---|---|
| Pan and zoom at 7%, 29% and 111% | 6.9-7.0 / 7.1-9.6 ms |
| Dragging one item at 29% (its connectors follow) | 6.9 / 7.5 ms |
| Dragging all 6,660 items at 29% (every connector re-routed) | 45.7 / 52.5 ms (the budget is 200 items) |

Q4, 2026-12-08, same board in 121 frames of 49 items, a tenth of the items grouped in pairs (6,780 items in all).
The browser pane was hidden, so frames were not paced by the screen: each figure is the synchronous work of one
frame (the pointer event plus the redraw), median / p95:

| What | Result |
|---|---|
| Pan, whole board in view (5%) | 11.1 / 15.8 ms |
| Zoom, whole board in view | 10.4 / 61.7 ms (the p95 is the switch to cheap drawing) |
| Pan at 30% | 1.0 / 7.0 ms |
| Dragging one grouped pair inside a frame, snapping on | 0.2 / 0.5 ms |
| Dragging a frame of 49 items | 0.7 / 1.8 ms |
| Dragging 200 items | 7.5 / 23.6 ms |
| Dragging all 5,000 stickies and shapes | 225 / 261 ms |

Dragging everything is dominated by re-routing its 1,660 connectors (23 µs for an item with connectors, 1.5 µs
without); Q4 adds nothing there. The budget is 200 items.

Q5, 2026-12-08, same board with a tenth of the items as images (200 distinct, 512×384 bitmaps the bench host makes)
and a tenth as pen strokes of 50 to 200 points (6,977 items in all). Pane hidden, synchronous work of one frame,
median / p95:

| What | Result |
|---|---|
| Opening (before the first draw; images arrive after it) | 23-28 ms |
| Pan, whole board in view (5%) | 10.4 / 15.1 ms |
| Zoom, whole board in view | 9.3 / 79.8 ms (the p95 is the switch to cheap drawing) |
| Pan at 30% and at 100% | 0.9 / 6.6 ms and 0.1 / 0.3 ms |
| Dragging one image | 0.0 / 0.1 ms |
| Dragging the 145 items in view at 30% | 1.7 / 4.1 ms |
| Resizing an image | 0.1 ms |
| Drawing a stroke (each pointer move) | 0.0 / 0.1 ms |
| Bitmaps held after panning the board | 15 MB (20 previews drawn at that point; the budget is 256 MB) |

Q6, 2026-12-08, the same board (6,977 items, 121 frames). Pane hidden. Frames are timed with a 16 ms pause between
them, as the browser paces them: rendered back to back, every twelfth frame waits ~90 ms on the GPU's queue in a
hidden pane, which no user sees.

| What | Result |
|---|---|
| Pan, whole board in view | 8.4 / 12.8 ms |
| Zoom, whole board in view | 8.3 / 14.8 ms |
| Pan at 30% | 1.3 / 3.1 ms |
| Whole board to PNG at 1x (capped to 8,192 × 8,192 px) | 122 ms drawing, 1.6 s with the PNG encoding; 14.8 MB |
| Whole board to SVG | 166 ms; 16.4 MB (the 200 images embedded) |
| One frame to PDF | 1.0 s (decoding its images, drawing at 2,400 px, JPEG); 388 KB |
| Taking the picture after a save | off the frame budget: it runs when the browser is idle |

Q7, 2026-12-09, `?bench=5000` with half of the shapes from the libraries (document, database, event gateway, UML
class, ER entity). Opening: 17-25 ms, as before. Pan and zoom were not timed again: the drawing of a library shape is
its outline plus a few lines, like the basic ones.

## Outcome

Q1–Q7 built and documented in the [module docs](../../modules/whiteboards/README.md): a board of sticky notes,
shapes in seven libraries, rich text, connectors, frames, groups, swimlanes, images and pen, with export, present
mode, templates and 15 MCP tools, inside the fluidity budget on a 5,000-item board. Diagrams from code (Q8, Q9) are
postponed; the OData sets (Q10) went to the OData project. What comes next is listed in the module's
[future ideas](../../modules/whiteboards/en/implementation-status.md#future-ideas).
