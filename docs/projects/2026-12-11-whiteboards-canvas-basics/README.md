# Whiteboards: canvas basics (W1)

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11).

The first wave of [Miro parity](../2026-12-11-whiteboards-miro-parity/README.md): what makes every diagram quicker to
draw. Most of it existed on the abandoned `feat/whiteboards-2` branch and is ported to the rebuilt engine.

## Scope

| Feature | Behavior |
|---|---|
| Quick add | One selected sticky note, shape or text shows a dot outside each side. A click on a dot puts a copy (same type, size and style, no text) on that side, past the items in the way, connected to it, and starts its text. Dragging from a dot draws a connector. |
| Snapping | Moving items snaps the selection's edges and center to the edges and centers of the items in view, within 6 screen pixels, and draws a guide line. Alt moves freely. |
| Copy and paste style | Ctrl+Alt+C keeps the first selected item's style; Ctrl+Alt+V gives it to the selection, each item only the fields its type takes. One undo step. |
| Line jumps | With the board's `lineJumps` on, a straight or elbow connector draws a small arc where it crosses a connector below it. |
| Background and start view | The board settings (top bar) pick the background color and save the current view as the one the board opens at, or clear it; they also turn line jumps on. |
| Links between items | Any item can carry a `link`: a web address or another item of the board. A small link mark shows at its top-right corner; a click on it opens the address in a new tab or shows the item. |
| Pen modes | The pen tool has four modes: pen, highlighter (wide and see-through), eraser (removes the strokes it touches) and lasso (selects what it circles). Pen and highlighter take a color. |

## Decisions

- **D1.** Links are an item field (`link`), not a rich-text mark, so shapes without text can carry one too. A link to
  an item is written `item:<id>`; one to an item that left the board does nothing.
- **D2.** The eraser removes whole strokes, not parts of them (Miro's object eraser). Only pen strokes are erased.
- **D3.** Snapping works while moving, not while resizing. Equal spacing guides are left out.
- **D4.** The highlighter is a pen stroke with `highlight: true`: three times as wide and drawn at 40% opacity.
- **D5.** Board settings are not undo steps (as before); they save with the board.

## Document changes

- Item envelope: optional `link` (`http`, `https` or `mailto` address, or `item:<id>`, up to 2,000 characters).
- `pen` data: optional `highlight` (true or false).
- No change to `board` (`background`, `view` and `lineJumps` were already accepted).

## Outcome

- Backend: the item envelope takes `link`, `pen` data takes `highlight` (6 + 2 new document tests).
- Web: the engine draws the background (with or without dots), fits `board.view` on opening, hops connectors with
  line jumps, snaps moves with guides, shows quick-add dots and link marks, and has the pen's four modes. The board's
  more menu holds the settings; the style bar has a link button and copy/paste style.
- Checked in the browser: background, line jumps, both kinds of link, quick add, snapping with and without Alt, copy
  and paste style, eraser, highlighter, lasso, saving the start view. Typing into the quick-add copy was not checked
  (synthetic input does not reach the editor).
- Left for later: snapping while resizing, equal-spacing guides, a preview of the quick-add copy on hover, an MCP tool
  for the board settings.
