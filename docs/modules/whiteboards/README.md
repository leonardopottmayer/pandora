# Whiteboards Module

> A whiteboard of our own ("Quadros"): an infinite board of shapes and sticky notes, edited in the browser and by
> agents through MCP, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: Q1 to Q3 built** (boards, engine base, basic shapes and sticky notes, selection, undo, autosave, MCP
> tools; rich text; connectors).
> The full documentation comes with step Q11; until then the [project](../../projects/2026-12-06-whiteboards/README.md)
> and its [Q1 contract](../../projects/2026-12-06-whiteboards/contracts/q1-contract.md) describe it.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`, tables `wbd001_board` (name, item
  count, archive) and `wbd002_board_content` (the JSON document and its version). Depends on no other module.
- **Document:** `{ "version": 1, "items": [...] }`; every item has `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z`
  and its type's own fields. Unknown types and fields are kept as they are.
- **Text:** `text` is a subset of the Notes block format: `paragraph`, `bulleted`, `numbered` (lists nest in
  `children`, 3 levels) and the marks bold, italic, underline, strike, code, link, color, highlight; at most 20,000
  characters. A plain string is read as plain text. `align` (left, center, right) is a style field. The web edits it
  with a TipTap editor of its own (`components/text/`); the canvas draws it (`engine/textLayout.ts`).
- **Connectors:** `type: "connector"` has no `x`, `y`, `w`, `h` or `rotation`: its ends place it. An end is
  `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) or a free point `{ x, y }`; it never attaches to
  another connector. Top-level `routing` (`straight`, `curved`, `elbow`) and `label` (rich text); `style` has `stroke`,
  `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` and `endArrow` (none, arrow, triangle, circle,
  diamond). Deleting an item deletes its connectors in the same step, in the web (one undo) and through MCP.
  `_add_items` takes a `key` per item, so one call can add two shapes and the connector between them.
- **Saving:** the web sends the whole document with the version it read (`PUT …/content`); a stale version answers
  409 `Whiteboards.VersionConflict`. MCP edits items one by one (add, update, delete) and retries once on a conflict.
- **REST:** `/api/v1.0/whiteboards/boards` (list, create, get, rename, archive, unarchive, delete, save content).
- **MCP:** `whiteboards_list_boards`, `_get_board`, `_create_board`, `_rename_board`, `_archive_board`,
  `_unarchive_board`, `_delete_board`, `_add_items`, `_update_items`, `_delete_items`; guide topic `whiteboards`.
- **Frontend:** `client-web/src/modules/whiteboards`. The engine (`engine/`) is plain TypeScript on Canvas 2D and
  imports nothing from the app (an ESLint rule holds it); it talks to the page through `EngineHost`. Item types and
  shapes are registered (`registerItemType`, `registerShape`), so a new one is one definition.
- **Permissions:** `whiteboards.boards.*`, under the `whiteboards` feature flag.
