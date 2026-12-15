[← Projects](README.md) · [English](../en/data-model.md)

# Modelo de dados

Schema `projects`, migrations em `migrations/migrations/projects/` (e a permissão do papel member em
`admin/20261209120011-insert-adm003-member-projects`). Cada etapa cria só as tabelas que usa; as outras da
spec (áreas, iterações, vínculos, boards, consultas…) vêm com as etapas delas.

| Tabela | O quê | Colunas principais |
|---|---|---|
| `prj001_project` | Um projeto | `key` única (CHECK `^[A-Z][A-Z0-9]{1,9}$`), `name`, `description`, `template` (basic/agile/scrum), `item_sequence`, `created_by`, `archived_at` |
| `prj002_member` | Quem está no projeto | PK (`project_id`, `user_id`), `role` (admin/member/reader) |
| `prj003_backlog_level` | Um nível do processo | `project_id`, `name`, `kind` (portfolio/requirement/task), `position` |
| `prj004_item_type` | Um tipo de item | `backlog_level_id`, `name`, `icon`, `color` CHAR(7), `allowed_parent_type_ids` uuid[], `description_template` (documento de blocos), `hidden_system_fields` text[], `is_enabled`, `position` |
| `prj005_state` | Um estado de um tipo | `item_type_id`, `name`, `color`, `category` (proposed/in-progress/resolved/completed/removed), `position` |
| `prj006_transition` | Uma mudança permitida | PK (`from_state_id`, `to_state_id`), `item_type_id`, `reasons` text[]; CHECK de ≠ para |
| `prj007_field` | Um campo customizado | `project_id`, `name` (único no projeto, sem diferenciar maiúsculas), `type`, `config` jsonb, `position` |
| `prj008_item_type_field` | Um campo num tipo | PK (`item_type_id`, `field_id`), `is_required`, `default_value` jsonb, `position` |
| `prj012_item` | Um item de trabalho | única (`project_id`, `number`); `item_type_id`, `parent_id`, `state_id`, `reason`, `custom` jsonb, `rank` (`COLLATE "C"`), `iteration_id`, `area_id`, `release_id` (SET NULL), `title`, `description` e `acceptance_criteria` jsonb, `priority` 1–4, estimativas numeric, datas, `tags` text[], `version`, `state_changed_at`, `closed_at` |
| `prj009_area` | Uma área | `project_id`, `parent_id` (a árvore), `name`, `position` |
| `prj011_release` | Uma release | `project_id`, `name` (único ignorando maiúsculas), `target_date`, `state` (planned/released/archived), `description` |
| `prj013_item_link` | Um vínculo | PK (`from_item_id`, `to_item_id`, `kind`: related/blocks/duplicates/predecessor); `related` guardado uma vez |
| `prj022_saved_query` | Uma consulta salva | `project_id`, `owner_id`, `name`, `query` jsonb, `is_shared` |
| `prj025_dashboard` | Um dashboard | `project_id` (cascade), `owner_id`, `name` (único por dono e projeto, sem diferenciar maiúsculas), `is_shared`, `widgets` jsonb (`[{ id, kind, title, x, y, w, h, config }]`) |
| `prj026_project_key_alias` | Uma chave antiga do projeto | PK `key`, `project_id` (cascade), `created_at`; reservada entre projetos |
| `prj010_iteration` | Uma iteração (sprint quando tem datas) | `project_id`, `parent_id` (a árvore), `name`, `start_date`, `end_date`, `goal`, `state` (planned/active/closed), `days_off` date[] (equipe), `position` |
| `prj021_capacity` | A capacidade de um membro numa sprint | PK (`iteration_id`, `user_id`), `hours_per_day`, `days_off` date[] |
| `prj016_board` | Um board | `project_id`, `backlog_level_id`, `kind` (kanban/sprint; um board de sprint por projeto), `name`, `card_fields` text[], `filter` jsonb, `style_rules` jsonb, `is_default` (um por nível), `position` |
| `prj017_board_column` | Uma coluna | `board_id`, `parent_id` (a árvore; nulo no topo), `name`, `color`, `wip_limit`, `definition_of_done`, `position` |
| `prj018_board_column_state` | O estado de uma folha por tipo | PK (`column_id`, `item_type_id`), `state_id` |
| `prj019_board_lane` | Uma raia | `board_id`, `name`, `is_default` (uma por board), `position` |
| `prj020_board_item` | Onde um cartão foi solto | PK (`board_id`, `item_id`), `column_id`, `lane_id` |
| `prj014_comment` | Um comentário | `item_id`, `author_id`, `body` jsonb, `edited_at`, `deleted_at` |
| `prj015_item_history` | Uma revisão | `item_id`, `changed_by`, `changed_at`, `changes` jsonb (`[{ field, old, new }]`) |
| `prj023_attachment` | Um arquivo da biblioteca num item | `item_id`, `library_file_id` (na biblioteca de `uploaded_by`), `uploaded_by`; as colunas antigas de arquivo não são mais gravadas |
| `prj024_file_blob` | Os bytes de antes da biblioteca | copiados para o Files; saem junto com as colunas antigas da `prj023` |

Excluir um projeto apaga em cascata membros, processo e itens; os comentários, o histórico e os anexos
de um item vão junto. Os arquivos ficam na biblioteca.

O próximo número de item é pego com
`UPDATE prj001_project SET item_sequence = item_sequence + 1 … RETURNING item_sequence`, dentro da
transação do item, então duas criações nunca pegam o mesmo número.

O `custom` de um item é um objeto JSON por id de campo. Remover um campo remove a chave dele de todos os itens
(`custom - '<id>'`); remover um estado ou um tipo apaga em cascata as transições e os campos do tipo.

O lugar de um cartão é calculado na leitura do board: a folha guardada em `prj020` enquanto ela ainda mapeia o
estado do item; senão a primeira folha mapeada para esse estado; senão a primeira da mesma categoria; senão a
primeira folha. A raia guardada, senão a padrão. Editar um item nunca mexe em `prj020`. Excluir uma raia leva os
cartões dela para a raia padrão; remover um estado ou um tipo apaga em cascata os mapeamentos que o usam.

O `rank` de um item é uma string fracionária sobre `0-9a-z`, comparada byte a byte; reordenar um item regrava só
a linha dele. Itens anteriores à J4 receberam o número com zeros à esquerda. Excluir uma iteração remove a
subárvore e limpa o `iteration_id` dos itens dela (com histórico).
