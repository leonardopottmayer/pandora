-- 20261212120003-alter-prj016-sprint-board.up.sql

-- A project gets one sprint board (on its requirement level) next to its kanbans; the one default board per level
-- stays a kanban rule.

ALTER TABLE projects.prj016_board
DROP CONSTRAINT ck_prj016_kind;

ALTER TABLE projects.prj016_board
ADD CONSTRAINT ck_prj016_kind CHECK (kind IN ('kanban', 'sprint'));

DROP INDEX projects.ux_prj016_default;

CREATE UNIQUE INDEX ux_prj016_default ON projects.prj016_board (backlog_level_id) WHERE is_default AND kind = 'kanban';

CREATE UNIQUE INDEX ux_prj016_sprint ON projects.prj016_board (project_id) WHERE kind = 'sprint';
