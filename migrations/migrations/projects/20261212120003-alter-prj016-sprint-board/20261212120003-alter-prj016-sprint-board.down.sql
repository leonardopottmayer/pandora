-- 20261212120003-alter-prj016-sprint-board.down.sql

-- The old CHECK has no sprint kind, so the sprint boards are deleted (their columns, lanes and card places go with
-- them by cascade); they come back on the next read of the boards after a new apply.

DELETE FROM projects.prj016_board WHERE kind = 'sprint';

DROP INDEX projects.ux_prj016_sprint;

DROP INDEX projects.ux_prj016_default;

CREATE UNIQUE INDEX ux_prj016_default ON projects.prj016_board (backlog_level_id) WHERE is_default;

ALTER TABLE projects.prj016_board
DROP CONSTRAINT ck_prj016_kind;

ALTER TABLE projects.prj016_board
ADD CONSTRAINT ck_prj016_kind CHECK (kind IN ('kanban'));
