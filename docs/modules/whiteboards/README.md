# Whiteboards Module

> A whiteboard of our own ("Quadros"): an infinite board of sticky notes, shapes, connectors, frames, images, icons,
> code, tables, swimlanes and mind maps, edited in the browser and by agents through MCP.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: built** — rebuilt from scratch on `feat/whiteboards-rebuild` (2026-12-11), from the lessons of
> [Whiteboards](../../projects/2026-12-06-whiteboards/README.md) and Whiteboards 2. What is left is under
> [Implementation status](en/implementation-status.md).

A board is one JSON document of items. Each item has a few common fields (`id`, `type`, `z`, `parent`, `locked`,
`tree`, and a box for the types that have one) and its type's own fields in `data`. The web saves the whole document
with the version it read; agents add, change and delete items one by one. Shapes and icons come from **packs** synced
from the code at startup. The board keeps earlier states of itself (the history) and the last picture the web took.

## Documentation

- [Overview](en/overview.md) — concepts, rules, each item type and the screens.
- [Architecture](en/architecture.md) — the backend, the Canvas 2D engine and how to add an item type or a pack.
- [Data model](en/data-model.md) — schema `whiteboards`, tables `wbd001`–`wbd010` and the document format.
- [API reference](en/api-reference.md) — REST endpoints and MCP tools.
- [Implementation status](en/implementation-status.md) — what each piece built and what is left.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`. Depends on no other module.
- **Frontend:** `client-web/src/modules/whiteboards`; the engine (`engine/`) imports nothing from the app and talks to
  it through `EngineHost`.
- **Permissions:** `whiteboards.boards.*`, `whiteboards.templates.*` and `whiteboards.packs.read`, under the
  `whiteboards` feature flag.
- **MCP:** 22 tools (`whiteboards_*`) and the guide topic `whiteboards`.
