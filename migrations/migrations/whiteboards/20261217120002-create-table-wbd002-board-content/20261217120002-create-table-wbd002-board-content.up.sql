-- 20261217120002-create-table-wbd002-board-content.up.sql

-- The document of a board: its items (core fields on top, the type's own fields in data) and board settings. The
-- document carries its own format version and the backend upgrades an older one when it reads it. version here is
-- the save counter: a save names the version it started from and is refused when another save got there first.

CREATE TABLE whiteboards.wbd002_board_content (
	board_id uuid NOT NULL,
	document jsonb NOT NULL,
	version INT NOT NULL DEFAULT 1,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd002_board_content
ADD CONSTRAINT pk_wbd002 PRIMARY KEY (board_id);

ALTER TABLE whiteboards.wbd002_board_content
ADD CONSTRAINT fk_wbd002_board FOREIGN KEY (board_id) REFERENCES whiteboards.wbd001_board (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd002_board_content
ADD CONSTRAINT ck_wbd002_version CHECK (version >= 1);
