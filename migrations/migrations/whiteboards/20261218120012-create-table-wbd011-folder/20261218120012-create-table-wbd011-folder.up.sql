-- 20261218120012-create-table-wbd011-folder.up.sql

-- A folder of the user's boards, inside another one (parent_id) or at the root (null). Deleting a folder moves what
-- it holds to its parent in the application first; the foreign keys only guard against a folder left dangling.

CREATE TABLE whiteboards.wbd011_folder (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	parent_id uuid NULL,
	name VARCHAR(100) NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd011_folder
ADD CONSTRAINT pk_wbd011 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd011_folder
ADD CONSTRAINT fk_wbd011_parent FOREIGN KEY (parent_id) REFERENCES whiteboards.wbd011_folder (id) ON DELETE SET NULL;

ALTER TABLE whiteboards.wbd011_folder
ADD CONSTRAINT ck_wbd011_parent CHECK (parent_id IS NULL OR parent_id <> id);

CREATE INDEX ix_wbd011_user_id ON whiteboards.wbd011_folder (user_id);
