-- 20261217120006-create-table-wbd006-file-blob.up.sql

-- The blob store behind the module's IFileStorage (DatabaseFileStorage): the bytes of images (wbd005), their
-- previews and board pictures (wbd003). The row id is the storage key they point at.

CREATE TABLE whiteboards.wbd006_file_blob (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	file_name VARCHAR(255) NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	content BYTEA NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd006_file_blob
ADD CONSTRAINT pk_wbd006 PRIMARY KEY (id);
