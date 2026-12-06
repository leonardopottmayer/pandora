[← Projects](../README.md) · [Português](../pt-BR/overview.md)

# Overview

## Concepts

| Concept | What it is |
|---|---|
| **Project** | A key (2–10 letters or digits, starting with a letter, unique in Pandora), a name, a description and its own copy of a process. Can be archived. |
| **Process** | The backlog levels, item types and states a project uses. A new project copies them from a template; changing one project never changes another. |
| **Template** | `basic` (Epic › Issue › Task; To Do, Doing, Done), `agile` (Epic › Feature › User Story / Bug › Task; New, Active, Resolved, Closed, Removed), `scrum` (Epic › Feature › Product Backlog Item / Bug › Task / Impediment). |
| **Backlog level** | portfolio, requirement or task. Each type belongs to one. |
| **Item type** | A name, color, icon and the types it may hang under (`allowedParentTypeIds`). |
| **State** | A name, a color and a category: proposed, in-progress, resolved, completed or removed. Each type has its own list; the first is where a new item starts. |
| **Work item** | Numbered per project (`PAN-12`, never reused). Title, rich-text description and acceptance criteria, priority 1–4, story points, original / remaining / completed work, start, due and target dates, tags. |

## Rules

- **Keys.** The project key never changes; an item's key is the project key and its number. The
  number comes from a counter on the project, taken in the same transaction as the item.
- **Hierarchy.** An item's parent is an item of the same project whose type the item's type allows,
  and never the item itself or one of its descendants. An item with children cannot be deleted.
- **State.** The state must belong to the item's type. Moving into a `completed` state sets
  `closedAt`; leaving it clears it.
- **Values.** Title 1–255 characters, priority 1–4, estimates zero or more, tags up to 40 characters
  (trimmed, duplicates dropped ignoring case).
- **Rich text** (description, acceptance criteria, comments) is a Notes block document
  (`{ "version": 1, "blocks": [...] }`), checked only for its shape, up to 1 MB. MCP tools take and give
  plain text instead (`#` headings, `-` bullets, `1.` lists).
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
  opens the item drawer; the row menu adds a child or deletes. `?item=PAN-12` opens that item.
- **The item drawer**: Details (every field, the description and criteria in the Notes editor, Save),
  Discussion, Attachments, Links (comes with J5) and History.
