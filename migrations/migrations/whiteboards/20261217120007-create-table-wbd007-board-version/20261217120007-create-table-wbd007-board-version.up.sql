-- 20261217120007-create-table-wbd007-board-version.up.sql

-- Earlier states of a board's document. A version is a copy of wbd002's document taken in the transaction of the
-- save that replaces it: after 10 minutes of editing, before an agent's change, before a restore, or by hand with a
-- name. The 100 newest unnamed versions of a board are kept; named ones are never pruned.

CREATE TABLE whiteboards.wbd007_board_version (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	board_id uuid NOT NULL,
	number BIGINT NOT NULL,
	-- edit, agent, restore or named.
	source VARCHAR(20) NOT NULL,
	-- The version a restore brought back; set on the version kept before that restore.
	restored_from BIGINT NULL,
	name VARCHAR(80) NULL,
	item_count INT NOT NULL,
	document jsonb NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd007_board_version
ADD CONSTRAINT pk_wbd007 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd007_board_version
ADD CONSTRAINT fk_wbd007_board FOREIGN KEY (board_id) REFERENCES whiteboards.wbd001_board (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd007_board_version
ADD CONSTRAINT ck_wbd007_source CHECK (source IN ('edit', 'agent', 'restore', 'named'));

CREATE UNIQUE INDEX uq_wbd007_board_number ON whiteboards.wbd007_board_version (board_id, number);
