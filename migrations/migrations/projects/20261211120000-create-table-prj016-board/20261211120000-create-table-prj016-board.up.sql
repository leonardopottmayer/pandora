-- 20261211120000-create-table-prj016-board.up.sql

-- A board of a project (J3: kanban only). Every backlog level has one default kanban named after it; extra
-- boards on a level are the user's.

CREATE TABLE projects.prj016_board (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	backlog_level_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	name VARCHAR(60) NOT NULL,
	card_fields TEXT[] NOT NULL DEFAULT '{id,assignee,tags}',
	is_default BOOLEAN NOT NULL,
	position INTEGER NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj016_board
ADD CONSTRAINT pk_prj016 PRIMARY KEY (id);

ALTER TABLE projects.prj016_board
ADD CONSTRAINT fk_prj016_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj016_board
ADD CONSTRAINT fk_prj016_backlog_level FOREIGN KEY (backlog_level_id) REFERENCES projects.prj003_backlog_level (id) ON DELETE CASCADE;

ALTER TABLE projects.prj016_board
ADD CONSTRAINT ck_prj016_kind CHECK (kind IN ('kanban'));

CREATE INDEX ix_prj016_project_id ON projects.prj016_board (project_id);

-- One default board per level.
CREATE UNIQUE INDEX ux_prj016_default ON projects.prj016_board (backlog_level_id) WHERE is_default;
