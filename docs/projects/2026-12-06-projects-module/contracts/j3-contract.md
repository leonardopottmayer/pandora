# Projects J3 — boards: shared contract

Repo G:\dev\pandora, branch feat/projects-module (J1 + J2 built). Spec: docs/projects/2026-12-06-projects-module/spec.md
§6 (boards), §8.1 (prj016–prj020), §8.6–8.7, §11 J3 ("done when": the board
"Rollout › Production release / Post-release monitoring" works, both leaves sharing *Resolved*). Read CLAUDE.md,
docs/architecture/en/coding-standards.md and the module docs in docs/modules/projects/en first; copy the J1/J2
patterns (commands + handlers per use case, ProjectAccess, controllers with envelopes, MCP tools in Presentation/Mcp,
tests in backend/tests/Pottmayer.Pandora.Modules.Projects.Tests and IntegrationTests/Modules/Projects).

## Scope of J3 (decided)

- Kanban boards only: one per backlog level (created automatically) plus any number of extra kanban boards on a
  level. The sprint board is J4 (it needs iterations).
- Column tree with no depth limit: group nodes (headers, optional WIP limit counting every card below) and leaf
  columns (name, color, optional WIP limit, optional definition of done). Leaves map one state per item type of the
  board's level (prj018); several leaves may share a state.
- Manual swimlanes with one default lane (cannot be deleted). Lanes from a field: later.
- Card settings: which fields a card shows (`id`, `assignee`, `tags`, `storyPoints`, `remainingWork`,
  `childrenProgress`, `dueDate`, plus custom field ids) — one list per board, not per type.
- Style rules need the query tree: they come with J5. No `filter` either (J5).
- WIP limits are shown, not enforced.
- Card order inside a column: by the item's number for now; drag-to-reorder within a column comes with the rank of
  J4. Moving between columns and lanes is J3.
- Items in a `removed`-category state do not show on boards; completed ones do.

## Migrations (timestamps 20261211120000+; folder pattern like J2's)

- `prj016_board`: id, project_id (FK prj001 cascade), backlog_level_id (FK prj003 cascade), kind VARCHAR(20) CHECK in
  ('kanban'), name VARCHAR(60), card_fields TEXT[] NOT NULL DEFAULT '{id,assignee,tags}', is_default BOOLEAN NOT NULL
  (the automatic board of its level), position INT, created_at.
- `prj017_board_column`: id, board_id (FK cascade), parent_id (FK self, cascade, null = top), name VARCHAR(60),
  color CHAR(7) NULL, wip_limit INT NULL CHECK > 0, definition_of_done TEXT NULL (plain text ≤ 1000), position INT.
- `prj018_board_column_state`: column_id (FK cascade), item_type_id (FK prj004 cascade), state_id (FK prj005
  cascade); PK (column_id, item_type_id).
- `prj019_board_lane`: id, board_id (FK cascade), name VARCHAR(60), is_default BOOLEAN, position INT; one default
  per board (partial unique index).
- `prj020_board_item`: board_id (FK cascade), item_id (FK prj012 cascade), column_id (FK prj017 cascade), lane_id
  (FK prj019 cascade); PK (board_id, item_id).

## Rules

- **Default boards.** Every backlog level has exactly one `is_default` kanban, named after the level. It is created
  with the project, with a new level (J2's CreateLevel) and — for projects that existed before J3 — on first read of
  the board list (idempotent `EnsureDefaultBoards`, inside the list handler's unit of work). Deleting a level
  cascades to its boards. The default board cannot be deleted; extra boards can.
- **Default columns** (for a new board): walk the level's types and their states in workflow order, skipping the
  `removed` category; one leaf per distinct state name (case-insensitive), in category then position order; each
  type maps, in each leaf, its state of that name, or else its first state of the same category as the leaf. Every
  non-removed state of every type thus maps to at least one leaf. One default lane named "Default" (pt-BR UI shows it
  translated).
- **Where a card sits** (computed when the board is read; nothing is rewritten): the stored prj020 column if that
  leaf still maps the item's current state for its type; else the first leaf (tree order, depth-first) mapped to the
  item's state; else the first leaf whose mapped states (any type) share the item's state category; else the first
  leaf. The lane: the stored lane if it still exists, else the default lane.
- **Moving a card** (`POST boards/{boardId}/move`): the target must be a leaf of the board that maps a state for the
  item's type (`Boards.ColumnNotMapped` otherwise). If that state differs from the item's: the workflow must allow it
  (`WorkflowRules.CheckTransition`, with the optional `reason`), the item changes state (version bump, `closedAt`,
  history entry, exactly like an item update) — and the request carries the item `version` (409 when stale). The
  card's place is upserted in prj020. When only the column or lane changes (two leaves sharing a state), a history
  entry records it under the field `board:{boardId}` as "Column name" → "Column name" (lane changes are not recorded).
- **Column tree edits.** Adding a child to a leaf turns it into a group: its state mappings move to the new child.
  Removing a column removes its subtree; the board must keep at least one leaf (`Boards.LastColumn`). Moving a column
  under one of its own descendants is refused (`Boards.InvalidColumnParent`). Mappings are only on leaves
  (`Boards.NotALeaf`). A mapping's state must belong to its type, and the type to the board's level
  (`Boards.InvalidMapping`).
- **Validation shown, not blocking**: the board DTO lists `unmappedStates` (type + state of the level's types, not
  removed, with no leaf) so the settings screen can warn; cards in those states still show by the fallback above.
- **Permissions**: reading boards = `projects.projects.read` + project Reader; editing boards, columns, lanes =
  `projects.projects.update` + project Admin; moving a card = `projects.items.update` + project Member.

## DTOs (camelCase JSON)

- `BoardSummaryDto(id, backlogLevelId, kind, name, isDefault, position)` — the list.
- `BoardDto(id, projectKey, backlogLevelId, kind, name, isDefault, cardFields: string[], columns: BoardColumnDto[]
  (top-level, tree), lanes: BoardLaneDto[], cards: BoardCardDto[], unmappedStates: { itemTypeId, stateId }[])`.
- `BoardColumnDto(id, parentId, name, color, wipLimit, definitionOfDone, position, isLeaf, mappings: { itemTypeId,
  stateId }[], cardCount (cards in the subtree), children: BoardColumnDto[])`.
- `BoardLaneDto(id, name, isDefault, position)`.
- `BoardCardDto(itemId, key, title, itemTypeId, stateId, columnId, laneId, version, assigneeId, tags, storyPoints,
  remainingWork, dueDate, childCount, childDoneCount (children in a completed-category state), custom (object))`.

## REST (base `/api/v1.0/projects`; `{id:guid}` constraints)

| Method | Route | Body | Returns |
|---|---|---|---|
| GET | `{key}/boards` | — (ensures the default boards) | BoardSummaryDto[] |
| POST | `{key}/boards` | `{ backlogLevelId, name }` (extra kanban, default columns and lane) | BoardDto |
| GET | `{key}/boards/{boardId}` | — | BoardDto |
| PUT | `{key}/boards/{boardId}` | `{ name, cardFields }` | BoardDto |
| DELETE | `{key}/boards/{boardId}` | — (`Boards.DefaultBoard` 409 for the default) | bool |
| POST | `{key}/boards/{boardId}/columns` | `{ parentId?, name, color?, wipLimit?, definitionOfDone? }` appended last among its siblings | BoardDto |
| PUT | `{key}/boards/{boardId}/columns/{columnId}` | `{ name, color?, wipLimit?, definitionOfDone? }` | BoardDto |
| POST | `{key}/boards/{boardId}/columns/{columnId}/move` | `{ parentId?, position }` (0-based among the new siblings) | BoardDto |
| DELETE | `{key}/boards/{boardId}/columns/{columnId}` | — | BoardDto |
| PUT | `{key}/boards/{boardId}/columns/{columnId}/states` | `[{ itemTypeId, stateId }]` replaces the leaf's mappings | BoardDto |
| POST | `{key}/boards/{boardId}/lanes` | `{ name }` | BoardDto |
| PUT | `{key}/boards/{boardId}/lanes/{laneId}` | `{ name }` | BoardDto |
| PUT | `{key}/boards/{boardId}/lanes/order` | `{ ids }` | BoardDto |
| DELETE | `{key}/boards/{boardId}/lanes/{laneId}` | — (`Boards.DefaultLane` 409); its cards go to the default lane | BoardDto |
| POST | `{key}/boards/{boardId}/move` | `{ itemId, version, columnId, laneId?, reason? }` | BoardCardDto |

Errors (add to Domain/Errors/BoardErrors.cs and both resx files, en + pt-BR): `Boards.NotFound`,
`Boards.ColumnNotFound`, `Boards.LaneNotFound`, `Boards.InvalidName` (1–60), `Boards.InvalidColor`,
`Boards.InvalidWipLimit`, `Boards.InvalidColumnParent`, `Boards.LastColumn`, `Boards.NotALeaf`,
`Boards.InvalidMapping`, `Boards.ColumnNotMapped`, `Boards.DefaultBoard`, `Boards.DefaultLane`,
`Boards.InvalidCardField`, `Boards.ItemNotOnBoard` (item not of the board's level, or removed). Validation errors
answer 422, conflicts 409 (the existing mapper).

## MCP tools (Presentation/Mcp/BoardTools.cs)

`projects_list_boards`, `projects_get_board` (columns tree, lanes, cards as summaries), `projects_create_board`,
`projects_update_board`, `projects_delete_board`, `projects_add_column`, `projects_update_column`,
`projects_move_column`, `projects_delete_column`, `projects_map_column_states`, `projects_add_lane`,
`projects_update_lane`, `projects_reorder_lanes`, `projects_delete_lane`, `projects_move_card` (by item key; reads
the version itself).

## Frontend (client-web/src/modules/projects)

- Project sub-navigation: the project page gets tabs/segmented links "Itens", "Quadros", and the admin "Processo"
  button stays. Route `projects/:key/boards` redirects to the first default board (the requirement level's, else the
  first); route `projects/:key/boards/:boardId` shows the board with a board picker (default boards first, grouped by
  level).
- The board: nested column headers drawn for any depth (group headers span their leaves), WIP badge "n/limit"
  turning to the warning color when over, definition of done in a tooltip on the leaf header, lanes as collapsible
  rows, cards with the chosen fields (type mark, key, title, assignee, tags, points, remaining, due date, children
  progress). Drag and drop with native HTML5 DnD (no new dependency) between leaves and lanes; a drop on a leaf that
  needs a reason opens a small reason picker; a refused drop shows the backend's message. Clicking a card opens the
  item drawer (`?item=KEY`). On narrow screens the board scrolls sideways inside its own container and each card has
  a "Mover para…" menu (leaf + lane) as the touch alternative to dragging.
- Board settings drawer (admin): General (name, card fields as checkboxes including the level's custom fields),
  Columns (the tree as an indented list: add column, add child, rename/color/WIP/DoD, move up/down, indent/outdent,
  delete; each leaf's state mapping as one select per item type of the level), Lanes (add, rename, reorder, delete).
  Shows the `unmappedStates` warning. "New board" (admin) asks level + name.
- i18n en + pt-BR; vitest for the pure helpers (column tree layout → header rows with spans; leaf order; WIP
  counts; drop target resolution).

## Rules for every agent

- Touch only the files you own; say in your report if you had to touch another.
- Never edit existing migrations; never print or commit secrets from appsettings; don't stage appsettings.json.
- Code, comments and docs in English; user-facing pt-BR only in resx / i18n.
- Build and run your tests before finishing (integration tests use Testcontainers/Docker).
- Commit on your worktree's branch with a conventional commit, a body that ends with a `Tests:` line, NO
  Co-Authored-By trailer. Do not push. Report branch, commit hash, decisions, anything not done.
