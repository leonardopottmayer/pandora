-- 20261211120004-create-table-prj020-board-item.up.sql

-- Where a card was put on a board. It is read with the item's state: a column that no longer maps the state is
-- ignored and the card falls back to the first leaf mapped to it.

CREATE TABLE projects.prj020_board_item (
	board_id uuid NOT NULL,
	item_id uuid NOT NULL,
	column_id uuid NOT NULL,
	lane_id uuid NOT NULL
);

ALTER TABLE projects.prj020_board_item
ADD CONSTRAINT pk_prj020 PRIMARY KEY (board_id, item_id);

ALTER TABLE projects.prj020_board_item
ADD CONSTRAINT fk_prj020_board FOREIGN KEY (board_id) REFERENCES projects.prj016_board (id) ON DELETE CASCADE;

ALTER TABLE projects.prj020_board_item
ADD CONSTRAINT fk_prj020_item FOREIGN KEY (item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

ALTER TABLE projects.prj020_board_item
ADD CONSTRAINT fk_prj020_column FOREIGN KEY (column_id) REFERENCES projects.prj017_board_column (id) ON DELETE CASCADE;

ALTER TABLE projects.prj020_board_item
ADD CONSTRAINT fk_prj020_lane FOREIGN KEY (lane_id) REFERENCES projects.prj019_board_lane (id) ON DELETE CASCADE;

CREATE INDEX ix_prj020_item_id ON projects.prj020_board_item (item_id);

CREATE INDEX ix_prj020_column_id ON projects.prj020_board_item (column_id);

CREATE INDEX ix_prj020_lane_id ON projects.prj020_board_item (lane_id);
