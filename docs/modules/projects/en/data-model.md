[← Projects](../README.md) · [Português](../pt-BR/data-model.md)

# Data model

Schema `projects`, migrations in `migrations/migrations/projects/` (and the member-role grant in
`admin/20261209120011-insert-adm003-member-projects`). Each step creates only the tables it uses; the
spec's other tables (areas, iterations, links, boards, queries…) come with their steps.

| Table | What | Key columns |
|---|---|---|
| `prj001_project` | A project | `key` unique (CHECK `^[A-Z][A-Z0-9]{1,9}$`), `name`, `description`, `template` (basic/agile/scrum), `item_sequence`, `created_by`, `archived_at` |
| `prj002_member` | Who is in a project | PK (`project_id`, `user_id`), `role` (admin/member/reader) |
| `prj003_backlog_level` | A level of the process | `project_id`, `name`, `kind` (portfolio/requirement/task), `position` |
| `prj004_item_type` | An item type | `backlog_level_id`, `name`, `icon`, `color` CHAR(7), `allowed_parent_type_ids` uuid[], `description_template` (block document), `hidden_system_fields` text[], `is_enabled`, `position` |
| `prj005_state` | A state of a type | `item_type_id`, `name`, `color`, `category` (proposed/in-progress/resolved/completed/removed), `position` |
| `prj006_transition` | An allowed move | PK (`from_state_id`, `to_state_id`), `item_type_id`, `reasons` text[]; CHECK from ≠ to |
| `prj007_field` | A custom field | `project_id`, `name` (unique per project ignoring case), `type`, `config` jsonb, `position` |
| `prj008_item_type_field` | A field on a type | PK (`item_type_id`, `field_id`), `is_required`, `default_value` jsonb, `position` |
| `prj009_area` | An area | `project_id`, `parent_id` (the tree), `name`, `position` |
| `prj011_release` | A release | `project_id`, `name` (unique ignoring case), `target_date`, `state` (planned/released/archived), `description` |
| `prj013_item_link` | A link | PK (`from_item_id`, `to_item_id`, `kind`: related/blocks/duplicates/predecessor); `related` stored once |
| `prj022_saved_query` | A saved query | `project_id`, `owner_id`, `name`, `query` jsonb, `is_shared` |
| `prj025_dashboard` | A dashboard | `project_id` (cascade), `owner_id`, `name` (unique per owner and project ignoring case), `is_shared`, `widgets` jsonb (`[{ id, kind, title, x, y, w, h, config }]`) |
| `prj026_project_key_alias` | A former project key | PK `key`, `project_id` (cascade), `created_at`; reserved across projects |
| `prj010_iteration` | An iteration (a sprint when it has dates) | `project_id`, `parent_id` (the tree), `name`, `start_date`, `end_date`, `goal`, `state` (planned/active/closed), `days_off` date[] (team), `position` |
| `prj021_capacity` | A member's capacity in a sprint | PK (`iteration_id`, `user_id`), `hours_per_day`, `days_off` date[] |
| `prj016_board` | A board | `project_id`, `backlog_level_id`, `kind` (kanban/sprint; one sprint board per project), `name`, `card_fields` text[], `filter` jsonb, `style_rules` jsonb, `is_default` (one per level), `position` |
| `prj017_board_column` | A column | `board_id`, `parent_id` (the tree; null at the top), `name`, `color`, `wip_limit`, `definition_of_done`, `position` |
| `prj018_board_column_state` | A leaf's state per type | PK (`column_id`, `item_type_id`), `state_id` |
| `prj019_board_lane` | A lane | `board_id`, `name`, `is_default` (one per board), `position` |
| `prj020_board_item` | Where a card was dropped | PK (`board_id`, `item_id`), `column_id`, `lane_id` |
| `prj012_item` | A work item | unique (`project_id`, `number`); `item_type_id`, `parent_id`, `state_id`, `reason`, `custom` jsonb, `rank` (`COLLATE "C"`), `iteration_id`, `area_id`, `release_id` (SET NULL), `title`, `description` and `acceptance_criteria` jsonb, `priority` 1–4, estimates numeric, dates, `tags` text[], `version`, `state_changed_at`, `closed_at` |
| `prj014_comment` | A comment | `item_id`, `author_id`, `body` jsonb, `edited_at`, `deleted_at` |
| `prj015_item_history` | A revision | `item_id`, `changed_by`, `changed_at`, `changes` jsonb (`[{ field, old, new }]`) |
| `prj023_attachment` | A library file on an item | `item_id`, `library_file_id` (in the `uploaded_by` user's library), `uploaded_by`; the old file columns are no longer written |
| `prj024_file_blob` | The bytes before the library | copied to Files; to be dropped with the old `prj023` columns |

Deleting a project cascades to its members, process and items; an item's comments, history and
attachment rows go with it. Their files stay in the library.

The next item number is taken with
`UPDATE prj001_project SET item_sequence = item_sequence + 1 … RETURNING item_sequence`, inside the
item's transaction, so two creates never get the same number.

An item's `custom` is a JSON object keyed by field id. Removing a field removes its key from every item
(`custom - '<id>'`); removing a state or a type cascades to its transitions and type fields.

A card's place is computed when the board is read: the leaf stored in `prj020` while it still maps the item's
state, else the first leaf mapped to that state, else the first leaf of the same category, else the first leaf;
the stored lane, else the default lane. Item updates never touch `prj020`. Deleting a lane moves its cards to the
default lane; removing a state or type cascades to the mappings that use it.

An item's `rank` is a fractional string over `0-9a-z`, compared ordinally; ranking an item rewrites only its own
row. Items that existed before J4 got their zero-padded number. Deleting an iteration removes its subtree and
clears `iteration_id` on its items (with history).
