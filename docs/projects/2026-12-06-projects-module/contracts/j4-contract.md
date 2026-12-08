# Projects J4 — backlogs, rank, sprints, capacity: shared contract

Repo G:\dev\pandora, branch feat/projects-module (J1–J3 built, head 40b6479d). Spec:
docs/projects/2026-12-06-projects-module/spec.md §5.1–5.2, §8, §11 J4 ("done when": a sprint is planned against
capacity, run on its board and closed, moving what was left). Read CLAUDE.md, docs/architecture/en/coding-standards.md,
the module docs in docs/modules/projects/en and ADRs 0001–0004 in the project folder. Copy the J2/J3 patterns
(commands + handlers per use case, ProjectAccess, controllers, MCP tools, BoardEditor/Board aggregate of J3,
tests next to the J3 ones).

## Scope (decided)

- **Rank**: every item has a fractional string rank; backlogs and board columns sort by it.
- **Backlog** per backlog level: items of that level's types ordered by rank, completed hidden unless asked,
  removed never. Drag to reorder. A flat list (no tree view in J4).
- **Iterations** as a tree (`2026 › Q4 › Sprint 23`); an iteration with both dates is a sprint. Items get an
  `iterationId`. State `planned` / `active` / `closed` (several may be active; no rule against overlap).
- **Capacity** per sprint and member: hours per day and days off; plus the sprint's team days off.
- **Sprint board**: one board of kind `sprint` per project, on the requirement level, using the J3 engine (columns,
  lanes, settings, moves) but showing only the items of the sprint chosen in the request.
- **Closing a sprint**: items not in a `completed`-category state (and not removed) move to another iteration or
  back to the backlog (no iteration), each with a history entry; the sprint becomes `closed`.
- Not in J4: areas and releases (no step uses them yet; they come with J5's bulk edit and queries), backlog tree
  view, bulk actions (J5), forecasting.

## Migrations (timestamps 20261212120000+)

- `prj010_iteration`: id, project_id (FK cascade), parent_id (FK self cascade, null = top), name VARCHAR(60),
  start_date DATE NULL, end_date DATE NULL (CHECK both null or both set and end ≥ start), goal TEXT NULL (≤ 500),
  state VARCHAR(20) NOT NULL DEFAULT 'planned' CHECK in ('planned','active','closed'), days_off DATE[] NOT NULL
  DEFAULT '{}' (team days off), position INT, created_at.
- `prj021_capacity`: iteration_id (FK cascade), user_id uuid, hours_per_day NUMERIC(4,2) CHECK 0–24, days_off
  DATE[] NOT NULL DEFAULT '{}'; PK (iteration_id, user_id).
- `prj012_item`: ADD `rank VARCHAR(64) COLLATE "C"` (backfilled, then NOT NULL) and `iteration_id uuid NULL` FK
  prj010 ON DELETE SET NULL; index (project_id, rank). Backfill: `lpad(number::text, 6, '0')` per item — a valid
  rank in the alphabet below, ordered like the item numbers.
- `prj016_board.kind` CHECK widened to ('kanban','sprint'); the "one default board per level" partial unique index
  stays for kanban only (adjust it so it is `WHERE is_default AND kind = 'kanban'`), plus one sprint board per
  project (`WHERE kind = 'sprint'`). Never edit the J3 migrations; ALTER in new ones.

## Rank (Domain/ValueObjects/Rank.cs or Services/RankKeys.cs — pure, unit-tested)

- Alphabet `0-9a-z` (base 36, ordinal order), compared ordinally (C# `string.CompareOrdinal`, DB `COLLATE "C"`).
- `Between(string? before, string? after)` returns a string strictly between (null = open end); never ends with '0'
  so there is always room; throws on before ≥ after. New items get `Between(lastRankInProject, null)`.
- `POST /items/{itemKey}/rank { afterKey?, beforeKey? }` (the item goes right after `afterKey` / right before
  `beforeKey`; one of them, or both neighbours) recomputes only this item's rank; no version bump, no history
  (ordering is not a field change). Both neighbours must be in the same project.

## Rules

- **Iteration tree**: names 1–60, unique among siblings (ignoring case). Delete removes the subtree; items in it
  lose their iteration (with a history entry each). Move (`parentId`, `position`) never under its own subtree.
- **Sprint** = iteration with dates. State changes: `POST /iterations/{id}/start` (planned → active; must have
  dates) and `POST /iterations/{id}/close { moveTo: iterationId | null }` (active or planned → closed; `moveTo` must
  be another non-closed iteration of the project, or null for the backlog). A closed sprint stays closed
  (final in J4).
- **Item iteration**: `iterationId` on create/update item (REST, MCP, form); must be an iteration of the project
  and not closed (`Iterations.Closed` 422). History field `iteration` shows the iteration path text
  (`2026 › Q4 › Sprint 23`).
- **Capacity**: `PUT /iterations/{id}/capacity [{ userId, hoursPerDay, daysOff }]` replaces the list; users must be
  project members. Working days of a sprint = weekdays (Mon–Fri) between start and end inclusive, minus team days
  off; a member's capacity hours = hoursPerDay × (working days − own days off inside the sprint). Planned work =
  sum of `remainingWork` of the sprint's items not completed/removed, per assignee (null assignee = "unassigned"),
  plus total story points of the sprint's requirement-level items.
- **Sprint board**: created lazily on the first `GET {key}/boards` (like defaults) with the requirement level's
  default columns; listed with kind `sprint`. `GET {key}/boards/{boardId}?iterationId=` — for a sprint board the
  cards are the items of that iteration (the requirement level's items, plus none others); without `iterationId` a
  sprint board returns no cards. Kanban boards ignore the parameter. Moves work the same. The sprint board cannot
  be deleted.
- **Ordering**: board cards and backlog rows sort by rank. Moving a card within or across leaves may send
  `afterItemId?`/`beforeItemId?` in the move body to set the rank in the same call.

## DTOs (camelCase)

- WorkItemDto gains `rank` (string) and `iterationId` (guid?). BoardCardDto gains `rank`. BoardSummaryDto kind may
  be `sprint`.
- `IterationDto(id, parentId, name, startDate?, endDate?, goal?, state, daysOff: date[], position, path,
  isSprint, children: IterationDto[])` — `GET {key}/iterations` returns the tree.
- `BacklogDto(levelId, items: BacklogItemDto[])`, `BacklogItemDto(id, key, title, itemTypeId, stateId, rank,
  iterationId, assigneeId, storyPoints, remainingWork, parentId, parentKey, version)`.
- `SprintDto(iteration: IterationDto, workingDays: int, capacity: CapacityRowDto[], planned: PlannedRowDto[],
  totalCapacityHours, totalRemainingWork, totalStoryPoints, items: BacklogItemDto[])`,
  `CapacityRowDto(userId, hoursPerDay, daysOff, capacityHours)`, `PlannedRowDto(userId? , remainingWork)`.

## REST (base `/api/v1.0/projects`)

| Method | Route | Body / query | Returns | Permission (role) |
|---|---|---|---|---|
| GET | `{key}/backlogs/{levelId}` | `?showCompleted=false&iterationId=` (`none` = no iteration) | BacklogDto | read (reader) |
| POST | `items/{itemKey}/rank` | `{ afterKey?, beforeKey? }` | `{ rank }` | items.update (member) |
| GET | `{key}/iterations` | — | IterationDto[] (tree) | read (reader) |
| POST | `{key}/iterations` | `{ parentId?, name, startDate?, endDate?, goal? }` | IterationDto | update (admin) |
| PUT | `{key}/iterations/{id}` | `{ name, startDate?, endDate?, goal?, daysOff }` | IterationDto | update (admin) |
| POST | `{key}/iterations/{id}/move` | `{ parentId?, position }` | IterationDto[] | update (admin) |
| DELETE | `{key}/iterations/{id}` | — | bool | update (admin) |
| POST | `{key}/iterations/{id}/start` | — | IterationDto | update (admin) |
| POST | `{key}/iterations/{id}/close` | `{ moveTo? }` | `{ moved: int }` | update (admin) |
| GET | `{key}/iterations/{id}/sprint` | — | SprintDto | read (reader) |
| PUT | `{key}/iterations/{id}/capacity` | `[{ userId, hoursPerDay, daysOff }]` | SprintDto | update (admin) |
| POST | `{key}/boards/{boardId}/move` | J3 body + `afterItemId?`, `beforeItemId?` | BoardCardDto | as J3 |
| GET | `{key}/members` | — | `[{ userId, role, isMe }]` (for capacity rows; names come in J7) | read (reader) |

Errors (Domain/Errors/IterationErrors.cs + both resx): `Iterations.NotFound`, `Iterations.InvalidName`,
`Iterations.NameTaken`, `Iterations.InvalidDates`, `Iterations.InvalidParent`, `Iterations.NotASprint`,
`Iterations.InvalidState` (start/close from the wrong state), `Iterations.Closed`, `Iterations.InvalidMoveTarget`,
`Iterations.InvalidCapacity`, `Iterations.NotAMember`; `Items.InvalidRankNeighbour`; `Boards.SprintBoard`
(deleting it). 422 validation, 409 conflicts.

## MCP tools (Presentation/Mcp/PlanningTools.cs)

`projects_get_backlog`, `projects_rank_item` (by keys), `projects_list_iterations`, `projects_create_iteration`,
`projects_update_iteration`, `projects_move_iteration`, `projects_delete_iteration`, `projects_start_sprint`,
`projects_close_sprint`, `projects_get_sprint` (capacity and planned work), `projects_set_capacity`; and
`projects_create_item` / `projects_update_item` gain `iterationId`; `projects_get_board` gains `iterationId`.

## Frontend (client-web/src/modules/projects)

- Project views switch: Itens · Backlog · Quadros · Sprints.
- **Backlog** (`projects/:key/backlog/:levelId`, level picker; default the requirement level): rows by rank with
  type mark, key, title, state, iteration, points/remaining; drag to reorder (native DnD) calls rank with the new
  neighbours; "Mostrar concluídos" switch; inline quick create (title + type of the level, appended last); row menu
  "Mover para sprint…" (planned/active sprints + "Backlog") and open item drawer (`?item=`).
- **Sprints** (`projects/:key/sprints` → the active sprint, else the next planned one, else the iterations page;
  `projects/:key/sprints/:iterationId`): sprint picker, header with dates, goal, state and Start / Close buttons
  (admin). Close asks where unfinished items go (next sprints + Backlog) and shows the count moved. Tabs:
  **Backlog** (the sprint's items by rank, drag reorder, planned vs capacity bars per member and total),
  **Quadro** (the J3 BoardView on the sprint board with `iterationId`), **Capacidade** (rows per member: hours/day,
  days off as a multi-date picker, computed hours; team days off; admin edits).
- **Iterations** management (admin) as a tab "Iterações" in the Process settings page: the tree with add, add
  child, edit (name, dates, goal), move up/down/indent/outdent, delete.
- Item form and details: Iteration select (tree paths, closed ones disabled except the current value). History
  label for `iteration`.
- Board: drag within a column reorders (afterItemId/beforeItemId on the move).
- i18n en + pt-BR; vitest for pure helpers (rank neighbours from a drop index, capacity/working days display if
  computed on the client, sprint default choice, iteration tree paths).

## Rules for every agent

- Touch only the files you own; say in your report if you had to touch another.
- Never edit existing migrations; never print or commit secrets from appsettings; don't stage appsettings.json or
  .claude/.
- Code, comments and docs in English; user-facing pt-BR only in resx / i18n.
- Build and run your tests before finishing (integration tests use Testcontainers/Docker).
- Commit on your branch with a conventional commit whose body ends with a `Tests:` line, NO Co-Authored-By
  trailer. Do not push. Report branch, commit hash, decisions, anything not done.
