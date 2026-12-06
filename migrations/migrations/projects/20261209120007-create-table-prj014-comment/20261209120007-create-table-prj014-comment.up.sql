-- 20261209120007-create-table-prj014-comment.up.sql

-- The discussion on an item. body is a Notes block document; a deleted comment keeps its row.

CREATE TABLE projects.prj014_comment (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	item_id uuid NOT NULL,
	author_id uuid NOT NULL,
	body JSONB NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	edited_at TIMESTAMPTZ NULL,
	deleted_at TIMESTAMPTZ NULL
);

ALTER TABLE projects.prj014_comment
ADD CONSTRAINT pk_prj014 PRIMARY KEY (id);

ALTER TABLE projects.prj014_comment
ADD CONSTRAINT fk_prj014_item FOREIGN KEY (item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

CREATE INDEX ix_prj014_item_id ON projects.prj014_comment (item_id);
