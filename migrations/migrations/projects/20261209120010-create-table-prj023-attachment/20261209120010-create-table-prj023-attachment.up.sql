-- 20261209120010-create-table-prj023-attachment.up.sql

-- A file on an item. The bytes live in the module's IFileStorage (prj024); this row holds the metadata.

CREATE TABLE projects.prj023_attachment (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	item_id uuid NOT NULL,
	file_name VARCHAR(255) NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	storage_backend VARCHAR(20) NOT NULL,
	storage_key VARCHAR(255) NOT NULL,
	uploaded_by uuid NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE projects.prj023_attachment
ADD CONSTRAINT pk_prj023 PRIMARY KEY (id);

ALTER TABLE projects.prj023_attachment
ADD CONSTRAINT fk_prj023_item FOREIGN KEY (item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

CREATE INDEX ix_prj023_item_id ON projects.prj023_attachment (item_id);
