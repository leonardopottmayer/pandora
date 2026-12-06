[← Projects](../README.md) · [Português](../pt-BR/api-reference.md)

# API reference

## REST

Base `api/v1/projects`. Rich-text fields travel as a block document in a JSON string.

| Method | Route | Permission | What |
|---|---|---|---|
| GET | `/?archived=` | projects.read | The projects the user belongs to, with their role |
| POST | `/` | projects.create | Create (`key`, `name`, `description`, `template`); the creator is admin |
| GET | `/{key}` | projects.read | The project, its levels and its types with their states |
| PUT | `/{key}` | projects.update | Rename, change the description (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | The project, its items and files (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | The items, as summaries |
| POST | `/{key}/items` | items.create | Create (`itemTypeId`, `parentId`, `stateId`, `title`, fields); member |
| GET | `/items/{itemKey}` | items.read | One item (`PAN-12`), with its description as text too |
| PUT | `/items/{itemKey}` | items.update | Every field and the `version` it was loaded with; 409 when stale |
| DELETE | `/items/{itemKey}` | items.delete | Refused (409) while it has children |
| GET | `/items/{itemKey}/history` | items.read | Revisions, newest first |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | List, add (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Edit (author), delete (author or admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | List, upload (multipart `file`, up to 25 MB) |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Download, remove |

Errors: `Projects.NotFound` (also for a non-member), `Projects.Forbidden` (role too low),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge` and the validation errors of each field.

## MCP tools

In `Presentation/Mcp` (`ProjectTools`, `ItemTools`); text arguments are plain text, turned into blocks.

| Tool | What |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projects; one with its types and states (the ids the item tools take) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Manage projects (template defaults to agile) |
| `projects_list_items`, `projects_get_item` | Items of a project (by type or parent); one item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Create (with `parentKey`); update only the arguments given (an empty `parentKey` clears the parent); delete |
| `projects_get_item_history` | The revisions |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | The discussion |
| `projects_list_attachments`, `projects_delete_attachment` | Files; uploads go through the REST endpoint |
