[← Projects](README.md) · [English](../en/data-model.md)

# Modelo de dados

Schema `projects`, migrations em `migrations/migrations/projects/` (e a permissão do papel member em
`admin/20261209120011-insert-adm003-member-projects`). A J1 cria só as tabelas que usa; as outras da
spec (áreas, iterações, vínculos, boards, consultas…) vêm com as etapas delas.

| Tabela | O quê | Colunas principais |
|---|---|---|
| `prj001_project` | Um projeto | `key` única (CHECK `^[A-Z][A-Z0-9]{1,9}$`), `name`, `description`, `template` (basic/agile/scrum), `item_sequence`, `created_by`, `archived_at` |
| `prj002_member` | Quem está no projeto | PK (`project_id`, `user_id`), `role` (admin/member/reader) |
| `prj003_backlog_level` | Um nível do processo | `project_id`, `name`, `kind` (portfolio/requirement/task), `position` |
| `prj004_item_type` | Um tipo de item | `backlog_level_id`, `name`, `icon`, `color` CHAR(7), `allowed_parent_type_ids` uuid[], `is_enabled`, `position` |
| `prj005_state` | Um estado de um tipo | `item_type_id`, `name`, `color`, `category` (proposed/in-progress/resolved/completed/removed), `position` |
| `prj012_item` | Um item de trabalho | única (`project_id`, `number`); `item_type_id`, `parent_id`, `state_id`, `title`, `description` e `acceptance_criteria` jsonb, `priority` 1–4, estimativas numeric, datas, `tags` text[], `version`, `state_changed_at`, `closed_at` |
| `prj014_comment` | Um comentário | `item_id`, `author_id`, `body` jsonb, `edited_at`, `deleted_at` |
| `prj015_item_history` | Uma revisão | `item_id`, `changed_by`, `changed_at`, `changes` jsonb (`[{ field, old, new }]`) |
| `prj023_attachment` | Um arquivo num item | `item_id`, `file_name`, `content_type`, `size_bytes`, `storage_backend`, `storage_key`, `uploaded_by` |
| `prj024_file_blob` | Os bytes | o formato compartilhado do armazenamento de arquivos (`MapFileBlobs`), como nos outros módulos |

Excluir um projeto apaga em cascata membros, processo e itens; os comentários, o histórico e os anexos
de um item vão junto. Os bytes são apagados pelo handler depois do commit.

O próximo número de item é pego com
`UPDATE prj001_project SET item_sequence = item_sequence + 1 … RETURNING item_sequence`, dentro da
transação do item, então duas criações nunca pegam o mesmo número.
