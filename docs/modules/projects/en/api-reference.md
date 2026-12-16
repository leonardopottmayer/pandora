[← Projects](../README.md) · [Português](../pt-BR/api-reference.md)

# API reference

## REST

Base `api/v1/projects`. Rich-text fields travel as a block document in a JSON string.

| Method | Route | Permission | What |
|---|---|---|---|
| GET | `/?archived=` | projects.read | The projects the user belongs to, with their role |
| POST | `/` | projects.create | Create (`key`, `name`, `description`, `template`); the creator is admin |
| GET | `/{key}` | projects.read | The project and its process: levels, types with their states, transitions and fields, and the custom fields |
| PUT | `/{key}` | projects.update | Rename, change the description or the key (`key`; the old key stays an alias) (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | The project, its items and files (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | The items, as summaries (with `iterationId`) |
| POST | `/{key}/items` | items.create | Create (`itemTypeId`, `parentId`, `stateId`, `title`, fields, `reason`, `custom`); member |
| GET | `/items/{itemKey}` | items.read | One item (`PAN-12`), with its description as text too |
| PUT | `/items/{itemKey}` | items.update | Every field and the `version` it was loaded with; 409 when stale. `custom` changes only the keys given (null clears one) |
| DELETE | `/items/{itemKey}` | items.delete | Refused (409) while it has children |
| GET | `/items/{itemKey}/history` | items.read | Revisions, newest first |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | List, add (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Edit (author), delete (author or admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | List, upload (multipart `file`, up to 25 MB) |
| POST | `/items/{itemKey}/attachments/from-library` | items.update | `{ libraryFileId }`: attach a file already in the user's library, without a copy |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Download, remove (the file stays in the library) |

### Process (J2)

Under `/{key}/process`, permission `projects.update` and the project's admin role. Each change returns what it
changed; the whole process is read with `GET /{key}`.

| Method | Route | What |
|---|---|---|
| POST | `/levels` | Add a portfolio level (`name`), right above the requirement level |
| PUT | `/levels/{levelId}` | Rename any level |
| PUT | `/levels/order` | Order the portfolio levels (`ids`, top first, each once) |
| DELETE | `/levels/{levelId}` | Remove a portfolio level no type uses |
| POST | `/types` | Add a type (`backlogLevelId`, `name`, `icon`, `color`, `allowedParentTypeIds`, `descriptionTemplate`, `hiddenSystemFields`); it starts with New, Active, Resolved, Closed |
| PUT | `/types/{typeId}` | Edit a type (the same fields and `isEnabled`) |
| PUT | `/types/order` | Order the types |
| DELETE | `/types/{typeId}` | Remove a type no item uses; it leaves the other types' allowed parents |
| POST | `/types/{typeId}/states` | Add a state (`name`, `color`, `category`) |
| PUT | `/types/{typeId}/states/{stateId}` | Edit a state |
| PUT | `/types/{typeId}/states/order` | Order the states (the workflow order) |
| DELETE | `/types/{typeId}/states/{stateId}?moveTo=` | Remove a state; its items move to `moveTo` with a history entry |
| PUT | `/types/{typeId}/transitions` | Replace the transitions (`[{ fromStateId, toStateId, reasons }]`; `[]` allows any move) |
| POST | `/fields` | Add a custom field (`name`, `type`, `config`) |
| PUT | `/fields/{fieldId}` | Rename it or change its config; the type never changes |
| PUT | `/fields/order` | Order the fields |
| DELETE | `/fields/{fieldId}` | Remove a field and its values from every item |
| PUT | `/types/{typeId}/fields` | Replace a type's fields (`[{ fieldId, isRequired, defaultValue }]`, in form order) |

### Boards (J3)

Under `/{key}/boards`. Reading needs `projects.read` (reader); editing boards, columns and lanes
`projects.update` (admin); moving a card `items.update` (member). Each edit returns the whole board.

| Method | Route | What |
|---|---|---|
| GET | `` | The boards (each level's default board is created here if missing) |
| POST | `` | Add a kanban board (`backlogLevelId`, `name`) with default columns and lane |
| GET, PUT, DELETE | `/{boardId}` | The board with its column tree, lanes, cards and `unmappedStates`; rename and set `cardFields`; delete (not the default board) |
| POST | `/{boardId}/columns` | Add a column (`parentId?`, `name`, `color?`, `wipLimit?`, `definitionOfDone?`); under a leaf, the leaf's mappings move to it |
| PUT, DELETE | `/{boardId}/columns/{columnId}` | Edit; remove with its subtree (a board keeps one leaf) |
| POST | `/{boardId}/columns/{columnId}/move` | Move (`parentId?`, `position`), never under its own subtree |
| PUT | `/{boardId}/columns/{columnId}/states` | Replace a leaf's mappings (`[{ itemTypeId, stateId }]`) |
| POST, PUT, DELETE | `/{boardId}/lanes[/{laneId}]` | Add, rename, delete a lane (not the default one; its cards go to the default) |
| PUT | `/{boardId}/lanes/order` | Order the lanes |
| POST | `/{boardId}/move` | Move a card (`itemId`, `version`, `columnId`, `laneId?`, `reason?`); a state change goes through the workflow and needs the current `version` |

### Planning (J4)

| Method | Route | Permission (role) | What |
|---|---|---|---|
| GET | `/{key}/backlogs/{levelId}?showCompleted=&iterationId=` | read (reader) | The level's items by rank (`iterationId=none`: without iteration) |
| POST | `/items/{itemKey}/rank` | items.update (member) | Place the item after `afterKey` and/or before `beforeKey`; no version, no history |
| GET | `/{key}/members` | read (reader) | The members and their roles |
| GET, POST | `/{key}/iterations` | read / update (admin) | The iteration tree; add (`parentId?`, `name`, `startDate?`, `endDate?`, `goal?`) |
| PUT, DELETE | `/{key}/iterations/{id}` | update (admin) | Edit (also the team `daysOff`); delete with its subtree, clearing its items' iteration |
| POST | `/{key}/iterations/{id}/move` | update (admin) | Move (`parentId?`, `position`) |
| POST | `/{key}/iterations/{id}/start`, `/close` | update (admin) | Start a planned sprint; close it, moving unfinished items to `moveTo` (or the backlog) |
| GET | `/{key}/iterations/{id}/sprint` | read (reader) | Working days, capacity, planned work and the sprint's items |
| PUT | `/{key}/iterations/{id}/capacity` | update (admin) | Replace the capacity rows (`[{ userId, hoursPerDay, daysOff }]`) |

Items take `iterationId` on create and update (a closed iteration is refused, except the one the item already has);
`GET /{key}/boards/{boardId}?iterationId=` fills the sprint board; a card move may carry `afterItemId` /
`beforeItemId` to set the rank.

### Queries, links, areas, releases, bulk (J5)

| Method | Route | What |
|---|---|---|
| POST | `/{key}/query` | Run a query (`query` tree or `text`): columns, rows, groups, total, truncated |
| POST | `/{key}/query/parse`, `/{key}/query/format` | Text → tree; tree → text |
| GET, POST, PUT, DELETE | `/{key}/queries[/{id}]` | Saved queries (mine and shared; the owner edits, owner or admin deletes) |
| POST | `/{key}/items/bulk` | Bulk edit (`itemKeys`, `changes`, `clear`); all or nothing |
| GET, POST, DELETE | `/items/{itemKey}/links` | An item's links both ways; add (`kind`, `targetKey`); remove (`?kind=&targetKey=`) |
| GET, POST, PUT, DELETE | `/{key}/areas[/{id}]`, POST `/{key}/areas/{id}/move` | The area tree (admin edits) |
| GET, POST, PUT, DELETE | `/{key}/releases[/{id}]` | Releases (admin edits) |

Items take `areaId` and `releaseId`; `PUT /{key}/boards/{boardId}` takes `filter` and `styleRules`, and cards carry
`styleColor`. The query tree, fields, operators and text syntax are in
[ADR 0006](../../../projects/2026-12-06-projects-module/adr/0006-queries.md) and the [J5 contract](../../../projects/2026-12-06-projects-module/contracts/j5-contract.md).

### Reports, dashboards, roadmap (J6)

| Method | Route | What |
|---|---|---|
| GET | `/{key}/reports/burndown` | Per day of a sprint (`iterationId`, or `current=true`) or up to a release (`releaseId`): remaining, completed, scope and the ideal line; `metric` points, hours or count |
| GET | `/{key}/reports/velocity` | The last `count` closed sprints: committed and completed, and the average |
| GET | `/{key}/reports/cumulative-flow` | Per day from `from` to `to`: items in each category; narrowed by `levelId` or `savedQueryId` |
| GET | `/{key}/reports/lead-cycle` | Items completed in the window: lead and cycle days, with p50/p85/p95 and average |
| GET | `/{key}/reports/trend` | Per week: opened, closed and still open (default text `type = Bug`, or a saved query) |
| POST | `/{key}/reports/query-chart` | A saved query (or `query`/`text`) as a chart: `pie`, `bar`, `stacked-bar`, `pivot` (grouped by `groupBy`, split by `splitBy`, `count` or `sum:<field>`) or `trend` (the matches' flow in `flow`) |
| GET, POST, PUT, DELETE | `/{key}/dashboards[/{id}]` | Mine and the shared ones; the owner edits the name, sharing and the whole widget list (≤ 30 on a 12-column grid) |
| POST | `/{key}/dashboards/{id}/duplicate` | A personal copy ("X (copy)") |
| GET | `/{key}/roadmap` | A level's items (`levelId`, default the top one) with dates, their dependencies and the releases |

Reports replay each item's history day by day in the caller's time zone; an item counts as done in a `completed`
state ([ADR 0007](../../../projects/2026-12-06-projects-module/adr/0007-reports-from-history.md), [J6 contract](../../../projects/2026-12-06-projects-module/contracts/j6-contract.md)). Windows are capped at 366 days. A shared dashboard may only use
shared saved queries.

Errors: `Projects.NotFound` (also for a non-member), `Projects.Forbidden` (role too low),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge`, `Items.TransitionNotAllowed`, `Items.InvalidReason`,
`Items.UnknownField`, `Items.FieldRequired`, `Items.InvalidFieldValue`, the `Process.*`, `Fields.*`, `Boards.*`, `Iterations.*`, `Queries.*`, `Links.*`, `Areas.*`, `Releases.*`, `Reports.*` and `Dashboards.*` errors
(`Process.CategoryRequired`, `Process.TypeInUse`, `Process.LevelInUse`, `Fields.NameTaken`, `Boards.ColumnNotMapped`, `Boards.DefaultBoard`…) and the validation
errors of each field. Validation errors answer 422, conflicts 409.

## MCP tools

In `Presentation/Mcp` (`ProjectTools`, `ItemTools`, `ProcessTools`, `FieldTools`, `BoardTools`, `PlanningTools`, `QueryTools`, `LinkTools`, `AreaReleaseTools`, `ReportTools`, `DashboardTools`); text arguments are plain text,
turned into blocks.

| Tool | What |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projects; one with its process (the ids the item and process tools take) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Manage projects (template defaults to agile; `newKey` changes the key) |
| `projects_list_items`, `projects_get_item` | Items of a project (by type or parent); one item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Create (with `parentKey`, `reason`, `custom`); update only the arguments given (an empty `parentKey` clears the parent); delete |
| `projects_get_item_history` | The revisions |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | The discussion |
| `projects_list_attachments`, `projects_attach_library_file`, `projects_delete_attachment` | Files; uploads go through the REST endpoint |
| `projects_create_level`, `projects_update_level`, `projects_reorder_levels`, `projects_delete_level` | Backlog levels |
| `projects_create_type`, `projects_update_type`, `projects_reorder_types`, `projects_delete_type` | Item types; update changes only the arguments given |
| `projects_add_state`, `projects_update_state`, `projects_reorder_states`, `projects_delete_state` | A type's workflow states |
| `projects_set_transitions` | A type's transitions and their reasons |
| `projects_create_field`, `projects_update_field`, `projects_reorder_fields`, `projects_delete_field` | Custom fields |
| `projects_set_type_fields` | The custom fields on a type, required and default |
| `projects_list_boards`, `projects_get_board`, `projects_create_board`, `projects_update_board`, `projects_delete_board` | Boards; one with its columns, lanes and cards |
| `projects_add_column`, `projects_update_column`, `projects_move_column`, `projects_delete_column`, `projects_map_column_states` | The column tree and each leaf's states |
| `projects_add_lane`, `projects_update_lane`, `projects_reorder_lanes`, `projects_delete_lane` | Lanes |
| `projects_move_card` | Move a card by item key (reads the version itself) |
| `projects_get_backlog`, `projects_rank_item` | A level's backlog; place an item between neighbours |
| `projects_list_iterations`, `projects_create_iteration`, `projects_update_iteration`, `projects_move_iteration`, `projects_delete_iteration` | The iteration tree |
| `projects_start_sprint`, `projects_close_sprint`, `projects_get_sprint`, `projects_set_capacity` | Run a sprint; its capacity and planned work |
| `projects_run_query`, `projects_parse_query`, `projects_list_saved_queries`, `projects_run_saved_query`, `projects_save_query`, `projects_update_saved_query`, `projects_delete_saved_query` | Queries by tree or text; saved queries |
| `projects_bulk_edit`, `projects_list_links`, `projects_add_link`, `projects_remove_link` | Bulk edit; links |
| `projects_list_areas`, `projects_create_area`, `projects_update_area`, `projects_move_area`, `projects_delete_area`, `projects_list_releases`, `projects_create_release`, `projects_update_release`, `projects_delete_release` | Areas and releases |
| `projects_get_burndown`, `projects_get_velocity`, `projects_get_cumulative_flow`, `projects_get_lead_cycle_time`, `projects_get_trend`, `projects_run_query_chart` | Reports as numbers |
| `projects_list_dashboards`, `projects_get_dashboard`, `projects_create_dashboard`, `projects_update_dashboard`, `projects_delete_dashboard`, `projects_get_roadmap` | Dashboards (`get` returns each widget's numbers, or its error); the roadmap |
