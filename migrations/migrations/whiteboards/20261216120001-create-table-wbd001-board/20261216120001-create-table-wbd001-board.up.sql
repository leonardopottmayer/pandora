-- 20261216120001-create-table-wbd001-board.up.sql

-- A board: its owner, name and state. item_count and updated_at follow every save of its content (wbd002), so
-- the list never reads the documents.

CREATE TABLE whiteboards.wbd001_board (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	item_count INT NOT NULL DEFAULT 0,
	archived_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE whiteboards.wbd001_board
ADD CONSTRAINT pk_wbd001 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd001_board
ADD CONSTRAINT ck_wbd001_item_count CHECK (item_count >= 0);

CREATE INDEX ix_wbd001_user_id ON whiteboards.wbd001_board (user_id);
