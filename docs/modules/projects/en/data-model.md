[← Projects](../README.md) · [Português](../pt-BR/data-model.md)

# Data model

Schema `projects`, migrations in `migrations/migrations/projects/` (and the member-role grant in
`admin/20261209120011-insert-adm003-member-projects`). J1 creates only the tables it uses; the spec's
other tables (areas, iterations, links, boards, queries…) come with their steps.

| Table | What | Key columns |
|---|---|---|
| `prj001_project` | A project | `key` unique (CHECK `^[A-Z][A-Z0-9]{1,9}$`), `name`, `description`, `template` (basic/agile/scrum), `item_sequence`, `created_by`, `archived_at` |
| `prj002_member` | Who is in a project | PK (`project_id`, `user_id`), `role` (admin/member/reader) |
| `prj003_backlog_level` | A level of the process | `project_id`, `name`, `kind` (portfolio/requirement/task), `position` |
| `prj004_item_type` | An item type | `backlog_level_id`, `name`, `icon`, `color` CHAR(7), `allowed_parent_type_ids` uuid[], `is_enabled`, `position` |
| `prj005_state` | A state of a type | `item_type_id`, `name`, `color`, `category` (proposed/in-progress/resolved/completed/removed), `position` |
| `prj012_item` | A work item | unique (`project_id`, `number`); `item_type_id`, `parent_id`, `state_id`, `title`, `description` and `acceptance_criteria` jsonb, `priority` 1–4, estimates numeric, dates, `tags` text[], `version`, `state_changed_at`, `closed_at` |
| `prj014_comment` | A comment | `item_id`, `author_id`, `body` jsonb, `edited_at`, `deleted_at` |
| `prj015_item_history` | A revision | `item_id`, `changed_by`, `changed_at`, `changes` jsonb (`[{ field, old, new }]`) |
| `prj023_attachment` | A file on an item | `item_id`, `file_name`, `content_type`, `size_bytes`, `storage_backend`, `storage_key`, `uploaded_by` |
| `prj024_file_blob` | The bytes | the shared file-store shape (`MapFileBlobs`), like the other modules |

Deleting a project cascades to its members, process and items; an item's comments, history and
attachment rows go with it. The bytes are deleted by the handler after the commit.

The next item number is taken with
`UPDATE prj001_project SET item_sequence = item_sequence + 1 … RETURNING item_sequence`, inside the
item's transaction, so two creates never get the same number.
