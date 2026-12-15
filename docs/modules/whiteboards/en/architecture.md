[← Whiteboards](../README.md) · [Português](../pt-BR/architecture.md)

# Architecture

The module may become a product of its own, so both halves stand alone: the backend module depends on no other
module, and the web engine imports nothing from the app.

## Backend

`backend/src/Modules/Whiteboards/`, `Pottmayer.Pandora.Modules.Whiteboards.<Layer>`:

| Project | What |
|---|---|
| Abstractions | Module name, schema, feature flag and permissions. |
| Domain | `Aggregates/` (`Board`, `BoardContent`, `BoardVersion`, `BoardPicture`, `BoardImage`, `UserTemplate`, `Pack`, `PackItem`, `PackGrant`); `Documents/`, static functions over the document as a `JsonObject`: `BoardDocument` parses and checks it, `BoardEdits` adds, updates and deletes items, `BoardSettings`, `BoardTrees`, `RichText`, `ItemStyle`, `BoardColors`, and `Types/` with one `IBoardItemType` per item type, listed in `BoardItemTypes.BuiltIn`. |
| Application | Commands and queries; `Services/BoardDocumentEditor` (the read, change, check and save loop of the MCP item tools); `SystemPacks/` (the embedded pack files and `SystemPackSync`); `Importing/` (`DiagramImport`: one importer per Mermaid diagram type and one for draw.io, `GraphLayout` over MSAGL's layered layout, output checked with `BoardDocument.Parse`). |
| Infrastructure | `SystemPackSyncService`, the startup job that syncs the system packs. |
| Persistence | EF Core mappings and repositories; board pictures through the module's own `IFileStorage` on `wbd006_file_blob`; images live in the library (Files, through `ILibrary`). |
| Presentation | `WhiteboardsController`, `BoardImagesController`, `TemplatesController`, `PacksController`, `ImportController`; MCP tools in `Mcp/` (`BoardTools`, `BoardItemTools`). The guide topic lives in the Host (`Mcp/Guide/whiteboards.md`). |

- **The document is JSON, end to end.** The backend never maps items to classes: it walks a `JsonNode` tree, and
  each item type checks its own `data` (`Check`) and what may hold it (`CheckParent`).
- **A save replaces the document and bumps the version** in one statement that first copies the old document into
  `wbd007` when a version is due, so a refused save keeps nothing; `wbd001.item_count` and `updated_at` follow it.
- **MCP edits items, the web saves documents.** `whiteboards_add_items`, `_update_items` and `_delete_items` go
  through `BoardDocumentEditor`: read, change only the named fields, check, save with the version read, and retry once
  from a fresh read on a conflict.
- **Images and pictures** are checked and measured by the shared ImageSharp processor
  (`Shared.Infrastructure/Images`), which also cuts a frame out of the picture.
- **Tests:** `backend/tests/Pottmayer.Pandora.Modules.Whiteboards.Tests` (documents, item types, edits, trees, packs,
  boards and pictures).

## Engine (web)

`client-web/src/modules/whiteboards/engine/`, plain TypeScript on two canvases. It talks to the page only through
`EngineHost` (`host.ts`): theme colors and font, change callbacks, the text and title editors, links, and loading and
uploading images. The page (`pages/BoardPage.tsx`) is the host; `components/` holds the React parts around the
canvas (toolbar, style bar, shapes and icons panels, history and version preview, find bar, export, the TipTap text
editor).

| File | What |
|---|---|
| `Engine.ts` | Input (pointer, keyboard, wheel), tools, selection and the edit operations; every change goes through a command and lays the trees out in the same undo step. |
| `model.ts` | The document and item types, and `parseDocument`, which keeps what it cannot draw untouched. |
| `store.ts` | `ItemStore`: the items, their order, parents, tree children, the placed boxes of connectors. |
| `commands.ts` | `AddItems`, `RemoveItems`, `PatchItems`, `Batch` and `History`: undo keeps small inverses. |
| `spatial.ts` | `GridIndex`: what is in view and what is under the pointer. |
| `renderer.ts` | The scene canvas, and over it the interaction layer (selection, handles, guides); dragging redraws only the top one. |
| `textLayout.ts`, `text.ts` | Rich text layout, cached per item. |
| `registry.ts` | `ItemTypeDefinition` and the type registry (below). |
| `builtins.ts` | Registers what comes with the engine. |
| `items/` | One file per item type (`connector/` is a folder, with its routing). |
| `tree.ts` | Tree layout, branch lines, the collapsed badge and where a new node goes. |
| `shapes/`, `icons.ts`, `shapeIcon.ts` | Pack shapes and icons, drawn from the pack data. |
| `arrange.ts`, `transform.ts`, `clipboard.ts`, `images.ts`, `highlight.ts`, `minimap.ts`, `present.ts`, `picture.ts`, `export/` | Arranging, moving and resizing, the clipboard, the image cache, code colors (highlight.js), the minimap, present mode, the picture upload, PNG / SVG / PDF export. |

`new Engine(container, host, document, { readOnly: true })` is the read-only engine the version preview uses.

## Extending

Nothing in the core names a type: each one is a definition registered in one place.

### A new item type

1. **Backend:** an `IBoardItemType` in `Domain/Documents/Types` (`Name`, `HasBox`, `HoldsItems`, `Check`,
   `CheckParent`), added to `BoardItemTypes.BuiltIn`, with tests in `DocumentTests`.
2. **Web:** an `ItemTypeDefinition` in `engine/items/` (`type`, `defaultSize`, `create`, `draw`, `hitTest`,
   `textBox`, `styles`, and the optional hooks it needs: `place`/`attachedTo`, `slots`, `titles`, `divider`,
   `commands`, `container`), registered in `builtins.ts`; a tool in `ToolName` (`host.ts`) and the toolbar.
3. **MCP guide:** describe its fields in the `whiteboards` topic.

### A new pack

A JSON file in `Application/SystemPacks/` (a fixed `id`, `key`, `name`, `access`, `revision`, and items of kind
`shape`, `icon` or `template`); every JSON file there ships as an embedded resource. Raising its revision makes the next startup sync it; a pack the code drops is retired, not
deleted, so boards keep drawing it.
