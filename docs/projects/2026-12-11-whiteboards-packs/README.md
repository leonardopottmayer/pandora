# Whiteboards: packs (W3)

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11).

The third wave of [Miro parity](../2026-12-11-whiteboards-miro-parity/README.md): fuller diagram libraries, a
wireframe pack and the cloud vendors' architecture icons. No new item type and no change to the document format.

## Scope

| Pack (`key`) | Added |
|---|---|
| Flowchart (`flowchart`) | 12 shapes: stored data, internal storage, loop limit, sort, collate, extract, summing junction, or, card, paper tape, direct access storage, sequential access |
| BPMN (`bpmn`) | 22 shapes: user, service, script, send, receive, manual and business rule tasks; call activity, transaction, event subprocess; message, timer and signal start events; message and timer intermediate events; message, error and terminate end events; complex gateway; data input and output; message |
| UML (`uml`) | 13 shapes: action, flow final, send signal, accept event, time event, node, artifact, provided and required interfaces, frame, and the boundary, control and entity stereotypes |
| Wireframe (`wireframe`, new) | 25 controls (desktop, mobile and tablet screens, button, input, dropdown, search, text area, checkbox, radio, toggle, slider, stepper, progress bar, tabs, avatar, image, navigation bar, list item, card, dialog, alert, chip, pagination, calendar) and 2 templates (mobile sign-in, desktop dashboard) |
| AWS (`aws`, new) | 767 icons (service icons and light resource icons) and a web application template |
| Azure (`azure`, new) | 644 icons and a web application template |
| Google Cloud (`gcp`, new) | 45 product and category icons and an app-and-analytics template |
| Kubernetes (`kubernetes`, new) | 31 resource icons and a deployment template |

## Decisions

- **D1.** All four cloud vendors now, for personal use (the user's choice). The icons come from each vendor's own
  package, downloaded once with the user's approval; the generator only reads the SVGs.
- **D2.** Cloud icons are whole colored pictures, not paths on Lucide's grid: each set is one JSON chunk of cleaned SVG
  documents (`{slug: [title, svg]}`), loaded the first time an icon of it is drawn or the Cloud tab opens. The board
  draws them as images, so their only styles are the label's (size, font, alignment).
- **D3.** The SVGs are cleaned when generated: scripts, `foreignObject`, styles (class rules copied onto the elements
  first), editor metadata and external links are removed. An SVG export embeds the icon as its `data:` URL.
- **D4.** Icon keys are slugs of the vendor's names (`aws.amazon-simple-storage-service`) so they pass the backend's
  icon name check; the panel groups them by vendor and the vendor's own categories.

## Outcome

- Backend: four new icon packs (ids `…0003` to `…0006`) and the `wireframe` pack (`…001f`); `flowchart`, `bpmn` and
  `uml` revised. 22 system packs, 90 system templates.
- Web: the new shapes in `engine/shapes/`; cloud icon sets in `icons/` (`LICENSES.md` lists the sources and terms);
  a Cloud tab in the icons panel, with search across the loaded sets. A test checks every shape the packs list against
  its drawing (size and colors).
- Checked in the browser: the packs sync; the six new templates create boards that draw right (a first version drew
  most Google Cloud icons black, fixed by copying their class rules); every new shape on one board; the Cloud tab and
  search.
