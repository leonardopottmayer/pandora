-- 20261211120002-create-table-prj018-board-column-state.up.sql

-- The state a leaf column maps for each item type of its board's level. Several leaves may map the same state.

CREATE TABLE projects.prj018_board_column_state (
	column_id uuid NOT NULL,
	item_type_id uuid NOT NULL,
	state_id uuid NOT NULL
);

ALTER TABLE projects.prj018_board_column_state
ADD CONSTRAINT pk_prj018 PRIMARY KEY (column_id, item_type_id);

ALTER TABLE projects.prj018_board_column_state
ADD CONSTRAINT fk_prj018_column FOREIGN KEY (column_id) REFERENCES projects.prj017_board_column (id) ON DELETE CASCADE;

ALTER TABLE projects.prj018_board_column_state
ADD CONSTRAINT fk_prj018_item_type FOREIGN KEY (item_type_id) REFERENCES projects.prj004_item_type (id) ON DELETE CASCADE;

ALTER TABLE projects.prj018_board_column_state
ADD CONSTRAINT fk_prj018_state FOREIGN KEY (state_id) REFERENCES projects.prj005_state (id) ON DELETE CASCADE;

CREATE INDEX ix_prj018_item_type_id ON projects.prj018_board_column_state (item_type_id);

CREATE INDEX ix_prj018_state_id ON projects.prj018_board_column_state (state_id);
