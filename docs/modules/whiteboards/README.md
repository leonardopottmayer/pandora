# Whiteboards Module

> A whiteboard of our own ("Quadros"): an infinite board of shapes, sticky notes, connectors, frames, images and
> diagrams, edited in the browser and by agents through MCP, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: built** — Q1–Q7 of the [Whiteboards project](../../projects/2026-12-06-whiteboards/README.md)
> ([spec](../../projects/2026-12-06-whiteboards/spec.md)) and W1–W8 of
> [Whiteboards 2](../../projects/2026-12-09-whiteboards-2/README.md); diagrams from code are postponed and live Pandora
> items on a board were skipped.

A board is a JSON document of items the canvas only draws: sticky notes, shapes from seven libraries (basic,
flowchart, org chart, mind map, BPMN, UML, ER), connectors, frames that are also slides, groups, swimlanes, images and
pen strokes, icons, mind maps, code blocks, grids and flip cards. The web saves the whole document with its version;
agents add, change and delete items one by one. The board keeps earlier states of itself to go back to.

## Documentation

- [Overview](en/overview.md) — concepts, rules, each item type, the screens and the shortcuts.
- [Architecture](en/architecture.md) — the backend, the Canvas 2D engine and how to add an item type, a shape
  library or a template.
- [Data model](en/data-model.md) — schema `whiteboards`, tables `wbd001`–`wbd005`, the history and the document format.
- [API reference](en/api-reference.md) — REST endpoints and MCP tools.
- [Implementation status](en/implementation-status.md) — what each step built, what is left and future ideas.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`. Depends on no other module.
- **Frontend:** `client-web/src/modules/whiteboards`; the engine (`engine/`) imports nothing from the app and talks
  to it through `EngineHost`.
- **Permissions:** `whiteboards.boards.*` and `whiteboards.templates.read` / `.create`, under the `whiteboards`
  feature flag; the member role gets `whiteboards.*`.
- **MCP:** 18 tools (`whiteboards_*`) and the guide topic `whiteboards`.
