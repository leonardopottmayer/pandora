[← Projects](../README.md) · [Português](../pt-BR/overview.md)

# Overview

## Concepts

| Concept | What it is |
|---|---|
| **Project** | A key (2–10 letters or digits, starting with a letter, unique in Pandora), a name, a description and its own copy of a process. Can be archived. |
| **Process** | The backlog levels, item types and states a project uses. A new project copies them from a template; changing one project never changes another. |
| **Template** | `basic` (Epic › Issue › Task; To Do, Doing, Done), `agile` (Epic › Feature › User Story / Bug › Task; New, Active, Resolved, Closed, Removed), `scrum` (Epic › Feature › Product Backlog Item / Bug › Task / Impediment). |
| **Backlog level** | portfolio, requirement or task. Each type belongs to one. |
| **Item type** | A name, color, icon, the types it may hang under (`allowedParentTypeIds`), a description template, the system fields its form hides, its custom fields and whether new items can use it. |
| **State** | A name, a color and a category: proposed, in-progress, resolved, completed or removed. Each type has its own list; the first is where a new item starts. |
| **Transition** | An allowed move between two states of a type, with optional reasons. A type with no transitions allows any move. |
| **Custom field** | Defined once per project (text, long text, number, decimal, date, date-time, boolean, single or multi select, URL, user) and placed on types, required or not, with a default. |
| **Board** | A kanban view of one backlog level: a tree of columns (groups over leaves), lanes and cards. Each level has a default board; more can be added. |
| **Iteration** | A node of the iteration tree (`2026 › Q4 › Sprint 23`). With a start and an end date it is a sprint: planned, active, closed. |
| **Rank** | An item's place in the backlog and in board columns, a string between its neighbours. |
| **Work item** | Numbered per project (`PAN-12`, never reused). Title, rich-text description and acceptance criteria, priority 1–4, story points, original / remaining / completed work, start, due and target dates, tags. |

## Rules

- **Keys.** An admin can change the project key; the old one stays an alias that keeps resolving (links,
  `OLD-12`, queries) and stays reserved. An item's key is the project key and its number. The
  number comes from a counter on the project, taken in the same transaction as the item.
- **Hierarchy.** An item's parent is an item of the same project whose type the item's type allows,
  and never the item itself or one of its descendants. An item with children cannot be deleted.
- **State.** The state must belong to the item's type. Moving into a `completed` state sets
  `closedAt`; leaving it clears it.
- **Workflow.** With transitions, an item moves only along them; staying put is always allowed and a new item
  may start in any state. When the move lists reasons, the item's reason is one of them (or empty); the reason
  is kept while the state stays and recorded in the history.
- **Process edits.** Each category from proposed to completed that a type uses keeps at least one state.
  Removing a state moves its items to another state of the type, with a history entry each. A type with items
  cannot be removed (disable it); a level with types cannot be removed; only portfolio levels are added,
  ordered or removed.
- **Custom values.** Stored in the item's `custom`, keyed by field id, in a fixed shape per type (dates
  `yyyy-MM-dd`, select options by id, users by id and members only). A new item starts from the type's defaults;
  a required field must have a value; values of fields not on the type are refused. Removing a field removes
  its values. The history shows a custom value as text under `custom:{fieldId}`.
- **Values.** Title 1–255 characters, priority 1–4, estimates zero or more, tags up to 40 characters
  (trimmed, duplicates dropped ignoring case).
- **Rich text** (description, acceptance criteria, comments) is a Notes block document
  (`{ "version": 1, "blocks": [...] }`), checked only for its shape, up to 1 MB. MCP tools take and give
  plain text instead (`#` headings, `-` bullets, `1.` lists).
- **Boards.** Each leaf maps one state per type of the board's level; leaves may share a state. A card sits in
  the leaf it was dropped in while that leaf still maps its state, otherwise in the first leaf that does. Dropping a
  card on a leaf with another state changes the item's state through the workflow (with the item's version);
  moving between leaves of the same state only records the column change in the history (`board:{boardId}`).
  Adding a column under a leaf turns it into a group and hands it the leaf's states. WIP limits are shown, never
  enforced. Removed items stay off boards. The default board and lane cannot be deleted.
- **Sprints.** An item belongs to at most one iteration; a closed one takes no new items. Working days are the
  weekdays of the sprint minus the team's days off; a member's capacity is hours per day times their working days
  minus their own days off. Planned work is the remaining work of the sprint's open items. Closing a sprint moves
  every item not completed or removed to the chosen iteration or the backlog, each with a history entry. The
  sprint board is one board per project showing the chosen sprint's items.
- **Queries.** One query tree for the screen, the text box, the API, MCP and board filters and styles; values by
  name (types, states, iterations, areas, releases), custom fields by id. Evaluated in memory, up to 1000 rows.
  Bulk edit applies the single-item rules to every item first and changes nothing if one fails.
- **Concurrency.** Every item has a `version`. An edit sends the version it was loaded with; if the
  item changed meanwhile, the edit is refused with 409 and nothing is saved.
- **History.** Creating an item and every edit that changes something write a revision with the fields
  that changed, as readable text (a state's name, a parent's key). Adding or deleting a comment and
  adding or removing a file also write one.
- **Comments.** Only the author edits a comment; the author or a project admin deletes it. A deleted
  comment stays in the list as "deleted", without its body.
- **Attachments.** Any file up to 25 MB, in the shared file store (`prj024_file_blob`). Deleting an
  item or a project deletes its files after the commit.

## Roles

The creator of a project is its admin. Inside a project the role decides, on top of the permission:

| Role | Can |
|---|---|
| reader | read the project and its items |
| member | also create and edit items, comment and attach files |
| admin | also edit, archive and delete the project, and delete any comment |

Someone who is not a member gets 404 for the project and its items, as if they did not exist. J1 has
no screen to add members yet (J7).

## Screens

- **Projects** (`/projects`): the projects the user belongs to, with an archived switch; New project
  asks for key, name, template and description.
- **A project** (`/projects/:key`): the items as a tree, filtered by title or key and by type. A row
  opens the item drawer; the row menu adds a child or deletes. `?item=PAN-12` opens that item. Admins
  see a Process button. The Items / Boards switch leads to the boards.
- **Boards** (`/projects/:key/boards/:boardId`): the board picker grouped by level, the board with nested column
  headers, WIP badges, definition of done, collapsible lanes and cards; drag and drop or each card's "Move to" menu.
  Admins get the settings drawer (General, Columns, Lanes) and New board.
- **Backlog** (`/projects/:key/backlog/:levelId`): the level's items by rank, drag to reorder, quick create,
  "Move to sprint", show completed.
- **Sprints** (`/projects/:key/sprints/:iterationId`): the sprint picker, Start / Close, and the tabs Backlog
  (planned against capacity), Board and Capacity. Iterations are managed in Process › Iterations.
- **Queries** (`/projects/:key/queries`): saved queries, the filter builder and the text box, results with
  grouping, CSV and bulk edit. Areas and Releases are tabs of the Process screen; the item drawer's Links tab is live.
- **Reports** (`/projects/:key/reports`): one report at a time (burndown, burnup, velocity, cumulative flow, lead and
  cycle time, bug trend, a saved query's chart, count or list), its settings in the URL, CSV of the numbers and "Add
  to dashboard".
- **Dashboards** (`/projects/:key/dashboards/:dashboardId`): mine and the shared ones; the owner edits the name,
  sharing and widgets on a 12-column grid (move and size with buttons; one column on a phone); duplicate, delete.
- **Roadmap** (`/projects/:key/roadmap`): a level's items as bars by start and target date (a point for one date),
  months or quarters, the releases' dates, today, dependency arrows and the items without dates; a bar opens the item.
- **Process** (`/projects/:key/settings/process`): tabs Types (a drawer per type with General, States,
  Transitions and Fields), Fields and Levels.
- **The item drawer**: Details (the type's fields minus the hidden ones, its custom fields, the states the
  workflow allows and the reason, the description and criteria in the Notes editor, Save),
  Discussion, Attachments, Links (comes with J5) and History.
