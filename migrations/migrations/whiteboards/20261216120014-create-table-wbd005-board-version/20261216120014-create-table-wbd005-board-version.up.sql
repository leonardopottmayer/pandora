-- 20261216120014-create-table-wbd005-board-version.up.sql

-- Earlier states of a board's document (W8). A version is a copy of wbd002's document taken in the transaction of the
-- save that replaces it: after 10 minutes of editing, before an agent's change, before a restore, or by hand with a
-- name. The 100 newest unnamed versions of a board are kept; named ones are never pruned. Existing boards start with
-- no versions.
CREATE TABLE whiteboards.wbd005_board_version (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	board_id uuid NOT NULL,
	number BIGINT NOT NULL,
	created_at TIMESTAMPTZ NOT NULL,
	-- edit, agent, restore or named.
	source VARCHAR(20) NOT NULL,
	-- The version a restore brought back; set on the version kept before that restore.
	restored_from BIGINT NULL,
	name VARCHAR(80) NULL,
	item_count INT NOT NULL,
	document jsonb NOT NULL
);

ALTER TABLE whiteboards.wbd005_board_version
ADD CONSTRAINT pk_wbd005 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd005_board_version
ADD CONSTRAINT fk_wbd005_board FOREIGN KEY (board_id) REFERENCES whiteboards.wbd001_board (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd005_board_version
ADD CONSTRAINT ck_wbd005_source CHECK (source IN ('edit', 'agent', 'restore', 'named'));

CREATE UNIQUE INDEX uq_wbd005_board_number
ON whiteboards.wbd005_board_version (board_id, number);
