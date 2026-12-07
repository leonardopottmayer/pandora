-- 20261211120001-create-table-prj017-board-column.up.sql

-- A node of a board's column tree: a group (it has children) or a leaf (it holds cards and maps states).

CREATE TABLE projects.prj017_board_column (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	board_id uuid NOT NULL,
	parent_id uuid NULL,
	name VARCHAR(60) NOT NULL,
	color CHAR(7) NULL,
	wip_limit INTEGER NULL,
	definition_of_done TEXT NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj017_board_column
ADD CONSTRAINT pk_prj017 PRIMARY KEY (id);

ALTER TABLE projects.prj017_board_column
ADD CONSTRAINT fk_prj017_board FOREIGN KEY (board_id) REFERENCES projects.prj016_board (id) ON DELETE CASCADE;

ALTER TABLE projects.prj017_board_column
ADD CONSTRAINT fk_prj017_parent FOREIGN KEY (parent_id) REFERENCES projects.prj017_board_column (id) ON DELETE CASCADE;

ALTER TABLE projects.prj017_board_column
ADD CONSTRAINT ck_prj017_wip_limit CHECK (wip_limit IS NULL OR wip_limit > 0);

ALTER TABLE projects.prj017_board_column
ADD CONSTRAINT ck_prj017_definition_of_done CHECK (definition_of_done IS NULL OR char_length(definition_of_done) <= 1000);

CREATE INDEX ix_prj017_board_id ON projects.prj017_board_column (board_id);

CREATE INDEX ix_prj017_parent_id ON projects.prj017_board_column (parent_id);
