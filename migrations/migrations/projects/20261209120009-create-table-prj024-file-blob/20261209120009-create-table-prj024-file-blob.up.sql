-- 20261209120009-create-table-prj024-file-blob.up.sql

-- The bytes behind the module's IFileStorage (DatabaseFileStorage, keyed "projects"). The row id is the
-- storage key an attachment (prj023) points at. Same shape as finances.fin018_file_blob.

CREATE TABLE projects.prj024_file_blob (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	file_name VARCHAR(255) NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	content BYTEA NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE projects.prj024_file_blob
ADD CONSTRAINT pk_prj024 PRIMARY KEY (id);
