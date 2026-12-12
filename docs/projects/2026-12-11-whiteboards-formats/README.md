# Whiteboards: new formats (W5)

[Português](README.pt-BR.md)

**Status:** done (2026-12-11) on `feat/whiteboards-rebuild`.

Wave W5 of the [Miro parity plan](../2026-12-11-whiteboards-miro-parity/README.md): layers, stickers, a document on the
board, slides, a journey map and a user story map.

## Decisions (2026-12-11)

| # | Question | Decision |
|---|---|---|
| D1 | Document on the board | A `doc` item that looks like a page and holds the board's rich text, which gains headings, to-dos, quotes and dividers (Notes' block names). Not the Notes editor, not a link to a Notes page. |
| D2 | Journey map and story map | Two laid-out items (`journey`, `storymap`) with a side panel and drags, like the sequence diagram; the W2 templates move to them. |
| D3 | Stickers | Twemoji (graphics CC BY 4.0, `jdecked/twemoji` v17.0.3), cleaned into a lazy JSON chunk served by the web app, drawn as `icon` items named `emoji.<code>`; names and categories from `emoji-picker-react`'s data (already installed). Nothing is fetched at run time. |
| D4 | Slides | A `slide` item of its own (16:9, holds items like a frame) with notes and a background; present mode walks the slides when the board has any, else the frames. |
| D5 | Layers | Named layers in `board.layers`; an item names its `layer`. A hidden layer's items are not drawn, hit or exported; a locked layer's items cannot be selected. No layer = the base layer, always shown. |

## Format

**Board and items**

```json
{ "board": { "layers": [{ "id": "l1", "name": "Notes", "hidden": true, "locked": false }] },
  "items": [{ "id": "a", "type": "sticky", "layer": "l1", "...": "..." }] }
```

Up to 20 layers, unique ids (`^[A-Za-z0-9_-]{1,40}$`), names 1–100 characters; an item's `layer` names one of them.

**Rich text** gains blocks `heading` (`props.level` 1–3), `todo` (`props.checked`), `quote` and `divider` (no content).
Only the `doc` item's editor offers them; every text item draws them.

**Items**

| Type | Box | Holds items | `data` |
|---|---|---|---|
| `doc` | yes, never turned, height follows the text | no | `text`, `style` (`fontSize`, `font`, `fill`) |
| `slide` | yes, never turned, 16:9 | yes | `title`, `notes` (≤ 5,000 characters), `order`, `style` (`fill`) |
| `journey` | yes, never turned, height follows the lanes | no | `title`, `stages` (`id`, `name`), `lanes` (`id`, `name`, `kind`: `text` or `emotion`, `color`), `cells` (lane id → stage id → text), `scores` (stage id → −2…2), `style` |
| `storymap` | yes, never turned, size follows the stories | no | `title`, `activities` (`id`, `name`, `color`), `steps` (`id`, `activity`, `name`), `releases` (`id`, `name`), `stories` (`id`, `step`, `release`, `text`), `style` |

Limits: journey 1–20 stages and 1–12 lanes, cell text ≤ 500; story map 1–30 activities, 1–100 steps, 1–10 releases,
≤ 500 stories, texts ≤ 300.

## Steps

| # | Step |
|---|---|
| F1 | Layers: backend check, engine (draw, hit, select, export skip hidden), a layers panel (add, rename, hide, lock, remove, move the selection to a layer; stacking stays by `z`). |
| F2 | Stickers: download and clean Twemoji, the `emoji` icon set, a Stickers tab in the icons panel with categories and search, SVG export, `LICENSES.md`. |
| F3 | Document: rich text blocks (backend, canvas, editor), the `doc` item and tool, a to-do ticked with a click on the board. |
| F4 | Slides: the `slide` item and tool, a slides panel (order, title, notes), present mode on slides with the notes, a `presentations` pack with slide layouts. |
| F5 | Journey map: the item, its panel, drags of the emotion points; the research template moves to it. |
| F6 | Story map: the item, its panel, drags of stories between cells; the agile template moves to it. |
| F7 | Tests, docs, browser check. |

## Outcome

- Backend: `board.layers` and an item's `layer`; rich text blocks `todo`, `heading`, `quote`, `divider`; the `doc`,
  `slide`, `journey` and `storymap` item types with their checks; a swimlane may sit in a slide and the picture can be
  cut to a slide. A new `presentations` pack (5 decks); `research.customer-journey` and `agile.user-story-map` rebuilt
  on the new items. 23 system packs, 98 system templates.
- Web: the layers panel; 1,892 Twemoji stickers (`icons/emoji.json`, a Stickers tab with categories and search); the
  `doc` item with the block editor and to-dos ticked on the board; the `slide` item, the slides panel (order, titles,
  notes) and speaker notes in present mode (N); the `journey` and `storymap` items with their panels, emotion point and
  story drags. The engine's in-item drag hook now gets the text fit, and a `click` hook acts on a click in an item.
- Tests: 202 backend unit tests (layers, blocks, doc, slide, journey and story map cases), 14 integration tests;
  235 web tests (layers, doc, the rich text round trip, journey and story map drags and edits).
- Checked in the browser: the three new templates render (journey lanes and curve, story map cards and bands, a
  pitch deck); present mode walks the slides and N shows the notes; the slides panel reorders slides and saves; SVG
  export of the journey map; the layers panel and the Stickers tab open; a `doc` placed and saved. Not checked: the
  light theme, a doc's to-do clicked in the browser (covered by a unit test), drags of emotion points and stories in
  the browser (unit tests), the journey and story map panels in the browser.
