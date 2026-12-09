# Whiteboards 2 W4 — system design: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1–W3 and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md). Read CLAUDE.md,
docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** the shapes panel finds a general icon or a technology logo by name and drops it on the board, where it
scales sharp, recolors, takes a label and connects like a shape; the data flow, value stream and AI agent libraries
are in the panel; the seven new templates open from the template picker in en and pt-BR; an agent adds an icon by
name in `_add_items` and gets a clear error for a name that does not exist; each icon set's license is recorded in the
repo; engine and backend tests pass; the budgets are met on the 5,000-item board and the numbers are in the project
README.

## Decisions (confirmed 2026-12-09: A for all)

| # | Question | Options | Recommended |
|---|---|---|---|
| D1 | What an icon is on the board | **A** a new item type `icon`: `icon` names it (`lucide:server`, `simple:postgresql`), square, drawn from the set's SVG paths, an optional label under it, connectable. **B** a field on shapes: any shape can show an icon at its top left, no new item. **C** both. | **A**: what system design boards are made of (a logo with a name under it, linked by arrows); B is a later addition on top of A if boxes with a logo inside are missed. |
| D2 | Which sets | **A** Lucide (general, ~1,600, ISC) and Simple Icons (technology and brand logos, ~3,300, CC0). **B** Font Awesome Free, already installed (solid and brands, CC BY 4.0 with attribution); its brands miss PostgreSQL, Redis, Kafka, RabbitMQ. **C** Tabler (general, ~5,000, MIT) and Simple Icons. | **A**: Lucide's line style matches the board's shapes, Simple Icons has the logos system design needs; both need no attribution. |
| D3 | How the icons reach the browser | **A** one lazy chunk per set (names, paths, brand color), loaded when the icons section opens or a board has an icon, cached by the browser; nothing on boards without icons. **B** one SVG file per icon served on demand, plus a names list for the search. **C** a hand-picked subset (a few hundred) bundled with the board. | **A**: one request per set, no build step for thousands of files, the whole set searchable. Size measured and in the README; if a chunk passes 1 MB gzipped, fall back to C for that set. |
| D4 | Color | **A** a general icon draws in `style.stroke` (ink when none); a logo is stored with its brand color in `style.fill` when made (a `#rrggbb`), changed like any style. **B** logos always in brand color, not editable. **C** all icons one color, no brand colors. | **A**: the same rule as W3's branch colors: stored, visible, an agent and the user can change it. |
| D5 | Icon names for agents | **A** the backend keeps a names list of both sets (a generated, committed file) and rejects an unknown name, listing up to five close names in the error; no new tool. **B** a new tool `_find_icons(query)` as well. **C** no check: an unknown name draws a placeholder. | **A**: agents know Lucide and Simple Icons names, the error corrects the rest; B can come later if agents keep missing. |

Cloud provider service icons (the official AWS, Azure and Google Cloud sets) are out: their terms are not open
licenses. Simple Icons' general logos of those providers are in when the set has them.

## Scope of W4

- **Icons** (D1–D5): an "Icons" section in the shapes panel with a search box over both sets (name and Simple Icons'
  title), the results in a grid, click or drag to add (64 × 64, label empty). An icon keeps its ratio when resized,
  is drawn sharp at any zoom (vector paths, no bitmap), shows in SVG, PNG and PDF export, and its label is edited
  like a shape's text (`Enter` or double click), under it. Style panel: color, and for logos "brand color" to put it
  back. A board with an icon whose set fails to load draws the placeholder of a missing image.
- **Shape libraries** (catalog `shapes.json`, engine `shapes/`), each a section of the panel:
  - Data flow, `dfd`: Yourdon `process` (circle), `entity` (rectangle), `store` (two lines); Gane-Sarson
    `gs-process` (rounded, an id band on top), `gs-entity` (square with a shadow), `gs-store` (open on the right, an
    id cell on the left).
  - Value stream, `vsm`: `process` (a title and a data box section), `inventory` (triangle with an I), `factory`
    (supplier or customer), `truck`, `supermarket`, `kaizen` (burst), `operator`, `timeline` (the step line under the
    map).
  - AI agents, `ai`: `agent`, `model`, `memory`, `prompt`, `tool`, `vector-store`.
- **Templates** (built-in, en and pt-BR, as the existing ones): Venn (three circles that overlap, translucent), fishbone
  (head, spine, six cause bones), T-chart, decision tree (W3 tree, `right`, decision and outcome nodes), concept map
  (concepts linked by labeled connectors), data flow (Yourdon, a context level), cloud architecture (frames for the
  network zones, Lucide icons and Simple Icons logos for the services, connectors).
- Not in W4: icons inside shapes (D1 B), uploading an icon set, the user's own icon library, animated icons, cloud
  provider sets.

## Board document

- New item type `icon`: `icon` (`<set>:<name>`, set `lucide` or `simple`), `w`, `h` (equal), `text` (the label,
  rich text as a shape's), `style.stroke` (general icons), `style.fill` (logos).
- Catalog `shapes.json`: the three libraries.
- Templates may contain `icon` items.

## Backend

- `BoardItems`: the `icon` type checked on add, update and whole-document saves (known set and name, D5).
- `BoardIcons` (Domain): the names list (`IconSets/icons.json`, embedded, generated by `client-web`'s script from the two
  packages and committed); the close-names lookup for the error.
- MCP: `_add_items` and `_update_items` take `type: "icon"` and `icon`; a logo added without a color gets its brand
  color (the list keeps it). Guide topic `whiteboards`: icons, the three libraries, a small architecture example.
- Templates: the seven JSON files in `Application/Templates`.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `items/icon/` (new) | The icon type: draw from `Path2D` (fill for logos, stroke for Lucide), hit test, label under. |
| `icons.ts` (new) | Loads a set's chunk once, gives the paths of a name; a redraw when it arrives. |
| `shapes/dfd.ts`, `vsm.ts`, `ai.ts` (new) | The three libraries. |
| `export/` | Icons in SVG (as paths), PNG and PDF. |

### Web (`components/`, `pages/`)

- Shapes panel: the "Icons" section with search; the three library sections. Style panel on an icon: color, brand
  color. i18n en and pt-BR.
- `scripts/` (new script): builds the two set chunks and the backend's names list from `lucide-static` and
  `simple-icons` (dev dependencies, pinned); the licenses copied next to the chunks.

## Licenses

`client-web/src/modules/whiteboards/icons/LICENSES.md`: each set with its version, license and link, and Simple Icons'
note that the logos are trademarks of their owners (CC0 covers the drawings, not the marks).

## Tests

- Backend unit: an icon with a known name, an unknown set, an unknown name (the error lists close names), a logo
  getting its brand color, `w` and `h` kept equal; each template parses and passes the document checks.
- Integration: MCP adds an icon and a logo, reads them back; an unknown name fails with the hint.
- Engine (Vitest): an icon draws its paths (fill or stroke by set), hit test, label box; resize keeps the ratio; the
  libraries register with the catalog's sizes; export writes an icon as paths.

## Budgets

The 5,000-item board gets 300 icons (half logos): open, pan, zoom, numbers in the project README; each set chunk's
size gzipped and the time to open the icons section and to search.

## Docs in W4

- The module docs: overview (icons, the libraries, the templates), data model (the `icon` type), API reference, the
  guide topic.
- This project's README: W4 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, `npm run lint`, `npm test` and
`npm run build` in client-web; the board checked in the browser (light and dark).

## Built differently

- **Logos are a curated subset (D3 C).** The whole Simple Icons set came to 1.49 MB gzipped, over the 1 MB line, so
  the logo chunk holds 333 slugs listed in `client-web/scripts/board-logos.txt` (databases, queues, clouds, languages,
  frameworks, tools, services). Many common brands are not in Simple Icons at all (AWS, Azure, Java, Slack).
- **A whole-document save checks the icon's form only** (`lucide:` or `simple:` and a name), not that the name exists:
  an icon a later set drops is kept, as unknown types are. Adds and updates (REST items and MCP) check the name.
- **No id sections on the Gane-Sarson shapes.** The band and cell are drawn lines; the id is written in the text.
- **Click to place** an icon from the panel, as the other shapes; no drag from the panel.
- **A logo too close to the canvas color** (a black logo on the dark theme) is drawn in ink, so it stays visible.
- **The backend folder is `IconSets`**, not `Icons`: the backend's `.gitignore` ignores `Icon?` (a macOS file), which
  matched `Icons` and hid the folder from git.
- **Vitest config:** Vite 8.4 (the lockfile's version) refuses `?raw` imports from outside the project, so
  `vitest.config.ts` allows the module's backend folder, where the tests read the catalog.
