[← Whiteboards](../README.md) · [Português](../pt-BR/architecture.md)

# Architecture

The module may become a product of its own, so both halves stand alone: the backend module depends on no other
module, and the web engine imports nothing from the app.

## Backend

`backend/src/Modules/Whiteboards/`, `Pottmayer.Pandora.Modules.Whiteboards.<Layer>`:

| Project | What |
|---|---|
| Abstractions | Module name, schema, feature flag and permissions. |
| Domain | `Aggregates/` (`Board`, `BoardContent`, `BoardImage`); `Documents/`, static functions over the document as a `JsonObject` (`BoardDocument` reads and checks it, `BoardItems` adds, updates and deletes items, `BoardText` checks rich text, `BoardConnectors`, `BoardContainers`, `BoardMedia`, `BoardAlign`); `Shapes/` (`ShapeCatalog` over the embedded `shapes.json`). |
| Application | Commands and queries; `Services/BuiltInTemplates` over the embedded `Templates/*.json`. |
| Persistence | EF Core mappings and repositories; the images' bytes through the module's own `IFileStorage` (`DatabaseFileStorage` on `wbd004_file_blob`). |
| Presentation | `WhiteboardsController`, `BoardImagesController`, `BoardTemplatesController`; MCP tools in `Mcp/` (`BoardTools`, `BoardItemTools`) and the guide topic `whiteboards`. |

- **The document is JSON, end to end.** The backend never maps items to classes: it walks a `JsonNode` tree, checks
  what it knows and leaves unknown types and fields as they are. A save stores the document and bumps the version in
  one unit of work; `wbd001.item_count` and `updated_at` follow it, so the list never reads documents.
- **MCP edits items, the web saves documents.** An agent's `_add_items`, `_update_items` and `_delete_items` read the
  document, change only the fields they name, check it and save it with the version they read; on a conflict they
  retry once from a fresh read.
- **Images** are checked and measured by the shared ImageSharp processor (`Shared.Infrastructure/Images`); a WebP
  preview is made over 1024 px.
- **Tests:** `backend/tests/Pottmayer.Pandora.Modules.Whiteboards.Tests` (documents, containers, images and pens, shape
  libraries) and `IntegrationTests/Modules/Whiteboards` (REST and MCP).

## Engine (web)

`client-web/src/modules/whiteboards/engine/`, plain TypeScript on Canvas 2D. An ESLint rule forbids it to import the
app, React or antd: it talks to the page only through `EngineHost` (`host.ts`): theme colors and font, change
callbacks, opening the text and title editors, links, and loading and uploading images. The page
(`pages/BoardPage.tsx`) is the host; `components/` holds the React parts around the canvas (toolbar, style panel,
frames panel, export dialog, the TipTap text editor).

| File | What |
|---|---|
| `Engine.ts` | Input (pointer, keyboard, wheel), tools, selection, the edit operations; owns the rest. |
| `model.ts` | The document and item types. |
| `store.ts` | `ItemStore`: the items, their order (`layer`, then `z`), parents, placed boxes of connectors. |
| `commands.ts` | `AddItems`, `RemoveItems`, `PatchItems`, `Batch` and `History`: undo keeps small inverses, never a copy of the board. |
| `spatial.ts` | `GridIndex`: what is in view and what is under the pointer. |
| `renderer.ts` | Two canvases: the scene, and over it the interaction layer (selection, handles, guides, what is being dragged). Dragging redraws only the top one. Below `LOD_ZOOM` (0.3) items draw cheap (text as bars). |
| `textLayout.ts` | Rich text layout, cached per item until its text, width or style changes. |
| `registry.ts` | Item types and shapes (below). |
| `builtins.ts` | Registers what comes with the engine, the same way a plugin would. |
| `items/` | One folder per item type: `sticky`, `shape`, `connector` (with `routing.ts`), `frame`, `group`, `swimlane`, `image`, `pen`, `unknown`. |
| `shapes/` | One file per library, plus `common.ts` (outlines, padding, compartments). |
| `tools/`, `clipboard.ts`, `images.ts`, `minimap.ts`, `present.ts`, `export/` | Arranging and transforms, the system clipboard, the image cache, the minimap, present mode, PNG / SVG (`svgContext.ts`) / PDF (`pdf.ts`). |

Drawing happens on `requestAnimationFrame` only when something changed. The budget is 60 fps for pan, zoom, drag and
resize on a 5,000-item board and opening in under a second; the measurements per step are in the
[project](../../../projects/2026-12-06-whiteboards/README.md#measurements). `?bench=5000` on a board page generates
the test board.

## Extending

Nothing in the core names a type or a shape: each one is a definition registered in one place.

### A new item type

1. **Web:** a folder in `engine/items/` with an `ItemTypeDefinition` (`registry.ts`): `type`, `defaultSize`,
   `create`, `draw`, `hitTest`, `textBox`, `styles`, and the optional parts it needs (`connectable`, `sections`,
   `place`/`attachedTo` for one placed by other items, `ends`, `layer`, container behaviour). Register it in
   `builtins.ts`. A tool for it goes in `ToolName` (`host.ts`), the toolbar and, if it has a key, `shortcuts.ts`.
2. **Backend:** the document already keeps it. To check its fields and let MCP create it, add its rules to
   `Domain/Documents` (as `BoardMedia` does for images and pens) and its fields to `BoardItemChange` / `NewBoardItem`.
3. **MCP guide:** describe it in the `whiteboards` topic.

### A new shape library

1. **Web:** `engine/shapes/<library>.ts` with its `ShapeDefinition`s (`name` = `library.shape`, outline, `textBox`,
   optional `sections` and `decorate`), registered in `builtins.ts`; names and labels in the i18n files.
2. **Backend:** add the shapes to `Domain/Shapes/shapes.json` (size, sections, colors). The engine test
   `shapes.test.ts` fails when the two lists differ.
3. **Template:** a `Templates/<name>.json` in the Application project (name and items per language, items with
   `key`s so connectors can name them); it ships as an embedded resource.
4. New connector ends, if the notation needs them: an arrowhead in `items/connector/`, its name in
   `BoardConnectors`.

### A new kind of diagram

Today a diagram kind is a shape library plus its template (UML, ER, BPMN…). Diagrams from code (Mermaid's syntax)
are postponed; see the [project](../../../projects/2026-12-06-whiteboards/README.md).
