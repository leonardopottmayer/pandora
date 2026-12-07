[← Projects](../README.md) · [Português](../pt-BR/api-reference.md)

# API reference

## REST

Base `api/v1/projects`. Rich-text fields travel as a block document in a JSON string.

| Method | Route | Permission | What |
|---|---|---|---|
| GET | `/?archived=` | projects.read | The projects the user belongs to, with their role |
| POST | `/` | projects.create | Create (`key`, `name`, `description`, `template`); the creator is admin |
| GET | `/{key}` | projects.read | The project and its process: levels, types with their states, transitions and fields, and the custom fields |
| PUT | `/{key}` | projects.update | Rename, change the description (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | The project, its items and files (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | The items, as summaries |
| POST | `/{key}/items` | items.create | Create (`itemTypeId`, `parentId`, `stateId`, `title`, fields, `reason`, `custom`); member |
| GET | `/items/{itemKey}` | items.read | One item (`PAN-12`), with its description as text too |
| PUT | `/items/{itemKey}` | items.update | Every field and the `version` it was loaded with; 409 when stale. `custom` changes only the keys given (null clears one) |
| DELETE | `/items/{itemKey}` | items.delete | Refused (409) while it has children |
| GET | `/items/{itemKey}/history` | items.read | Revisions, newest first |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | List, add (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Edit (author), delete (author or admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | List, upload (multipart `file`, up to 25 MB) |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Download, remove |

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

Errors: `Projects.NotFound` (also for a non-member), `Projects.Forbidden` (role too low),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge`, `Items.TransitionNotAllowed`, `Items.InvalidReason`,
`Items.UnknownField`, `Items.FieldRequired`, `Items.InvalidFieldValue`, the `Process.*` and `Fields.*` errors
(`Process.CategoryRequired`, `Process.TypeInUse`, `Process.LevelInUse`, `Fields.NameTaken`…) and the validation
errors of each field. Validation errors answer 422, conflicts 409.

## MCP tools

In `Presentation/Mcp` (`ProjectTools`, `ItemTools`, `ProcessTools`, `FieldTools`); text arguments are plain text,
turned into blocks.

| Tool | What |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projects; one with its process (the ids the item and process tools take) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Manage projects (template defaults to agile) |
| `projects_list_items`, `projects_get_item` | Items of a project (by type or parent); one item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Create (with `parentKey`, `reason`, `custom`); update only the arguments given (an empty `parentKey` clears the parent); delete |
| `projects_get_item_history` | The revisions |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | The discussion |
| `projects_list_attachments`, `projects_delete_attachment` | Files; uploads go through the REST endpoint |
| `projects_create_level`, `projects_update_level`, `projects_reorder_levels`, `projects_delete_level` | Backlog levels |
| `projects_create_type`, `projects_update_type`, `projects_reorder_types`, `projects_delete_type` | Item types; update changes only the arguments given |
| `projects_add_state`, `projects_update_state`, `projects_reorder_states`, `projects_delete_state` | A type's workflow states |
| `projects_set_transitions` | A type's transitions and their reasons |
| `projects_create_field`, `projects_update_field`, `projects_reorder_fields`, `projects_delete_field` | Custom fields |
| `projects_set_type_fields` | The custom fields on a type, required and default |
