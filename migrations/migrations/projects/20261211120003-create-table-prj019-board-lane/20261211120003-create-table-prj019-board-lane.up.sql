-- 20261211120003-create-table-prj019-board-lane.up.sql

-- A manual swimlane of a board. Each board has one default lane, which cannot be deleted.

CREATE TABLE projects.prj019_board_lane (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	board_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	is_default BOOLEAN NOT NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj019_board_lane
ADD CONSTRAINT pk_prj019 PRIMARY KEY (id);

ALTER TABLE projects.prj019_board_lane
ADD CONSTRAINT fk_prj019_board FOREIGN KEY (board_id) REFERENCES projects.prj016_board (id) ON DELETE CASCADE;

CREATE INDEX ix_prj019_board_id ON projects.prj019_board_lane (board_id);

-- One default lane per board.
CREATE UNIQUE INDEX ux_prj019_default ON projects.prj019_board_lane (board_id) WHERE is_default;
