# Projects J5 — queries, saved queries, bulk edit, links, areas, releases: shared contract

Repo G:\dev\pandora, branch feat/projects-module (J1–J4 built, head 5cabe60c). Spec:
docs/projects/2026-12-06-projects-module/spec.md §5.3, §6.3 (style rules, board filter), §8.3, §8.4, §8.7, §11 J5
("done when": "My open bugs in the current sprint" is saved, written as text, run through MCP with the same result,
and bulk-moved to the next sprint). Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/modules/projects/en
and ADRs 0001–0005 in the project folder. Copy the J2–J4 patterns.

## Scope (decided)

- **OData is not in J5**: it ships with the OData project (docs/projects/2026-12-06-odata), which builds the shared
  tars package first. The spec allows this.
- Areas (tree) and releases, with `areaId` / `releaseId` on items.
- Links between items (`related`, `blocks`, `duplicates`, `predecessor`) and the item's Links tab.
- The query tree, its text syntax (parse and format on the server), running a query (flat or tree, columns, sort,
  group by with counts and sums), saved queries (personal or shared), CSV export (client side from the results).
- Bulk edit.
- Board filter and style rules (deferred from J3) as query trees.
- Queries are evaluated **in memory** over the project's items (loaded with their history only when the query uses
  `was-ever`/`changed-since`). ponytail: fine for a single user's projects; translate to SQL if a project passes a
  few tens of thousands of items. Result rows capped at 1000 (`truncated: true`).

## Migrations (timestamps 20261213120000+; ALTER, never edit old ones)

- `prj009_area`: id, project_id (FK cascade), parent_id (FK self cascade), name VARCHAR(60), position INT.
- `prj011_release`: id, project_id (FK cascade), name VARCHAR(60) unique per project ignoring case, target_date
  DATE NULL, state VARCHAR(20) CHECK in ('planned','released','archived') DEFAULT 'planned', description TEXT NULL
  (≤ 2000), created_at.
- `prj012_item`: ADD area_id (FK prj009 ON DELETE SET NULL), release_id (FK prj011 ON DELETE SET NULL).
- `prj013_item_link`: from_item_id, to_item_id (FKs prj012 cascade), kind VARCHAR(20) CHECK in
  ('related','blocks','duplicates','predecessor'), created_by uuid, created_at; PK (from_item_id, to_item_id, kind);
  CHECK from ≠ to. `related` is stored once (either direction) — adding B related A when A related B exists is a
  conflict.
- `prj022_saved_query`: id, project_id (FK cascade), owner_id uuid, name VARCHAR(100), query JSONB, is_shared BOOL,
  created_at, updated_at; unique (project_id, owner_id, lower(name)).
- `prj016_board`: ADD filter JSONB NULL, style_rules JSONB NOT NULL DEFAULT '[]'.

## The query (JSON, camelCase)

```json
{
  "filter": { "and": [
    { "field": "type", "op": "eq", "value": "Bug" },
    { "field": "category", "op": "in", "value": ["proposed", "in-progress"] },
    { "field": "assignee", "op": "eq", "value": "@me" },
    { "field": "iteration", "op": "eq", "value": "@current-sprint" },
    { "not": { "field": "tags", "op": "contains", "value": "wontfix" } },
    { "field": "children", "op": "match", "value": { "field": "state", "op": "eq", "value": "Active" } }
  ] },
  "sort": [ { "field": "priority", "dir": "asc" }, { "field": "rank", "dir": "asc" } ],
  "columns": ["key", "title", "type", "state", "assignee", "remainingWork"],
  "groupBy": "state",
  "mode": "flat"
}
```

- Node: `{ "and": [Node] }` | `{ "or": [Node] }` | `{ "not": Node }` | `{ "field", "op", "value"? }`. Depth ≤ 10,
  ≤ 100 conditions (`Queries.TooComplex`). `mode`: `flat` | `tree` (tree: matching items plus their ancestors up to
  the top, ancestors marked `matched: false`).
- **Fields** (system ids; names compare ignoring case):
  `key` (text), `title` (text), `type` (type name), `state` (state name, any type), `category` (proposed /
  in-progress / resolved / completed / removed), `reason`, `assignee` (user id or `@me`), `priority` (number),
  `tags` (list), `storyPoints`, `originalWork`, `remainingWork`, `completedWork` (numbers), `startDate`,
  `dueDate`, `targetDate`, `createdAt`, `changedAt`, `closedAt` (dates), `iteration` (path text
  `2026 › Q4 › Sprint 23`, or `@current-sprint`), `area` (path), `release` (name), `parent` (item key),
  `hasChildren` (boolean), `rank` (sort only), `custom:<fieldId>` (by the field's type), and relation fields
  `children`, `parent`, `linked:<kind>` (kinds above plus `blocked-by`, `duplicated-by`, `successor` for the inverse
  direction) with op `match` and a Node value.
- **Operators**: `eq`, `neq` (all scalar fields; on `tags`/multi-select = has), `in`, `not-in` (value list),
  `contains`, `not-contains`, `starts-with` (text; `contains` on `tags` = has that tag), `lt`, `lte`, `gt`, `gte`,
  `between` (value `[from, to]`; numbers, dates), `empty`, `not-empty` (no value), `under` (iteration/area: the
  node or below), `was-ever` (state/category/assignee/iteration: the current value or any past one in the history),
  `changed-since` (state/assignee/iteration/any field name: a history entry for it on or after the date),
  `match` (relations).
- **Macros**: `@me` (the caller), `@today` with offsets `@today-7` / `@today+3`, `@current-sprint` (the active
  sprint containing today, else the first active one, else nothing matches).
- Unknown fields, operators a field does not take, and bad values answer 422 `Queries.Invalid` with a message that
  names the condition. Custom fields go by id in the tree and by name in the text.

## Text syntax (one parser and one formatter, in the backend; unit-tested both ways)

```
type = Bug and state in category in-progress and assignee = @me and iteration = @current-sprint
priority <= 2 and (tags contains "ui" or title contains 'login') and not area under "Backend › Identity"
"Timebox hours" > 4 and children matches (state = Active) and linked:blocks matches (type = Bug)
dueDate between @today and @today+14 and assignee is empty and state was ever Resolved
order by priority asc, rank
```

- Keywords ignore case: `and or not in is empty was ever changed since under matches between order by asc desc
  contains starts with`. `!=`, `<`, `<=`, `>`, `>=`, `=`, `not in`, `not contains`, `is not empty`.
- `state in category X` (and `state in category (X, Y)`) is sugar for `category = X` / `category in (X, Y)`.
- Values: quoted strings ('…' or "…"), numbers, dates `yyyy-MM-dd`, macros, bare words (letters, digits, `-`, `_`,
  `.`), lists `(a, b)`. Field names: system ids, `custom` field names (quote names with spaces), `linked:<kind>`.
- `POST /{key}/query/parse { text }` → `{ query }` (filter + sort); `POST /{key}/query/format { query }` →
  `{ text }`. Parse errors answer 422 `Queries.Syntax` with the position. format(parse(text)) is stable.

## Running

`POST /{key}/query { query? , text? }` (exactly one) →
`QueryResultDto(query, text, columns: QueryColumnDto[] {field, label}, rows: QueryRowDto[] {id, key, parentId,
matched, values: { [field]: string | number | null }}, groups: QueryGroupDto[] | null {value, count, sums: {[field]:
number}}, total, truncated)`. Display values are text (type/state names, iteration path, dates `yyyy-MM-dd`,
assignee user id). Sums are over the numeric columns. Default columns when none: key, title, type, state,
assignee. Default sort: rank.

## Saved queries

`GET {key}/queries` (mine + shared by others) → `SavedQueryDto(id, name, query, isShared, ownerId, isMine)`;
`POST {key}/queries { name, query, isShared }`; `PUT {key}/queries/{id}` (owner only, `Queries.NotOwner` 403-like
→ use the existing Forbidden error); `DELETE {key}/queries/{id}` (owner or project admin). Names 1–100, unique per
owner (`Queries.NameTaken` 409). The query is validated on save.

## Bulk edit

`POST {key}/items/bulk { itemKeys: string[] (1–500), changes: { stateId?, reason?, assigneeId?, iterationId?,
areaId?, releaseId?, priority?, parentKey?, addTags?: string[], removeTags?: string[], custom?: { [fieldId]:
value } }, clear?: ("assignee"|"iteration"|"area"|"release"|"parent"|"priority")[] }` → `{ updated: int }`.
All-or-nothing: every item is validated with the same rules as a single update (workflow, allowed parent, closed
iteration, custom fields of its type — a field not on an item's type is refused) before any change; one history
entry and one version bump per changed item; items with nothing to change are skipped. Errors name the item
(`Items.BulkFailed` with the first item's key and the inner message, 422).

## Links

`GET /items/{itemKey}/links` → `ItemLinkDto(kind, direction: "outgoing"|"incoming", label (e.g. "blocks",
"blocked by"), item: { id, key, title, itemTypeId, stateId })[]`; `POST /items/{itemKey}/links { kind, targetKey }`
(member; same project; `Links.Self`, `Links.Exists` 409, `Links.InvalidKind`); `DELETE
/items/{itemKey}/links?kind=&targetKey=`. Adding or removing writes a history entry on the source item (field `link`,
text like "blocks PAN-7"). Deleting an item cascades its links.

## Areas and releases

- `GET/POST {key}/areas` (tree like iterations: `AreaDto(id, parentId, name, position, path, children)`),
  `PUT/DELETE {key}/areas/{id}`, `POST {key}/areas/{id}/move { parentId?, position }`. Delete removes the subtree
  and clears `areaId` on its items (history). Names unique among siblings.
- `GET/POST {key}/releases` → `ReleaseDto(id, name, targetDate?, state, description?)`, `PUT/DELETE
  {key}/releases/{id}`. Delete clears `releaseId` on its items (history).
- Items: `areaId`, `releaseId` on create/update (REST, MCP, form; null clears on PUT like iterationId), in
  WorkItemDto, in the history (`area` path, `release` name).
- Permissions: read = projects.read (reader); edit = projects.update (admin).
- Errors: `Areas.NotFound`, `Areas.InvalidName`, `Areas.NameTaken`, `Areas.InvalidParent`, `Releases.NotFound`,
  `Releases.InvalidName`, `Releases.NameTaken`, `Releases.InvalidState`, `Releases.InvalidDescription`.

## Board filter and style rules

`PUT {key}/boards/{boardId}` gains `filter: Node | null` and `styleRules: [{ filter: Node, color: "#RRGGBB" }]`
(≤ 20 rules). A board shows only the cards matching its filter (on top of level and sprint). Each card gets
`styleColor` = the color of the first matching rule, or null. BoardDto gains `filter` and `styleRules`.
`Boards.InvalidStyleRule` for a bad color or rule.

## MCP tools (new files under Presentation/Mcp)

QueryTools: `projects_run_query` (`query` JSON or `text`), `projects_parse_query`, `projects_list_saved_queries`,
`projects_run_saved_query`, `projects_save_query`, `projects_update_saved_query`, `projects_delete_saved_query`.
ItemTools / new tools: `projects_bulk_edit`, `projects_list_links`, `projects_add_link`, `projects_remove_link`,
`projects_list_areas`, `projects_create_area`, `projects_update_area`, `projects_move_area`, `projects_delete_area`,
`projects_list_releases`, `projects_create_release`, `projects_update_release`, `projects_delete_release`;
`projects_create_item` / `projects_update_item` gain `areaId`, `releaseId`; `projects_update_board` gains `filter`,
`styleRules`.

## Frontend (client-web/src/modules/projects)

- Project views switch gains **Consultas** (`projects/:key/queries` and `projects/:key/queries/:queryId`).
- **Queries page**: left list of saved queries (Minhas / Compartilhadas) with New; the editor: a **filter builder**
  (nested and/or groups, not, field picker incl. custom fields and relations, operator by field kind, value input
  by kind: type/state/category/iteration/area/release/assignee selects, macros offered, dates, numbers, tags) and a
  **text box** kept in sync through `query/parse` and `query/format` (editing one updates the other; a syntax error
  shows under the box with its position and leaves the builder as it was); columns picker, sort list, group by,
  flat/tree; Run; Save / Save as (name, shared switch) / Delete. Results: a table (tree mode indents and greys the
  unmatched ancestors), group headers with count and sums, total and "truncated" note, Export CSV (client side),
  row checkboxes → **Bulk edit** drawer. A row opens the item drawer.
- **Bulk edit** drawer (shared component): state (only if all selected items share a type; else hidden), reason,
  assignee (me / clear), iteration, area, release, priority, parent, add/remove tags, a custom field; shows how many
  items; refusals show the backend message. Also on the Backlog page (row checkboxes).
- **Links tab** of the item drawer: list grouped by label, add (kind + item key search), remove.
- **Process settings**: tabs **Áreas** (tree editor like Iterações) and **Releases** (table with name, target date,
  state, description; add/edit/delete).
- Item form/details: Area and Release selects; history labels for `area`, `release`, `link`.
- **Board settings**: a "Filtro" section (the same filter builder, or "use saved query" which copies its filter)
  and "Regras de estilo" (list of rule → color). Cards show `styleColor` as a left border or tint.
- i18n en + pt-BR. Vitest for pure helpers (tree editing of filter nodes, operator lists by field kind, CSV
  building with quoting, tree-mode row nesting, bulk change payload building) and component tests for the builder
  and the bulk edit drawer.

## Rules for every agent

- Touch only the files you own; say in your report if you had to touch another.
- Never edit existing migrations; never print or commit secrets from appsettings; don't stage appsettings.json or
  .claude/.
- Code, comments and docs in English; user-facing pt-BR only in resx / i18n.
- Build and run your tests before finishing (integration tests use Testcontainers/Docker).
- Commit on your branch with a conventional commit whose body ends with a `Tests:` line, NO Co-Authored-By
  trailer. Do not push. Report branch, commit hash, decisions, anything not done.
