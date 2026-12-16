-- 20261226120005-create-table-fil012-file-blob.up.sql

-- Generic blob store behind IFileStorage/DatabaseFileStorage: the bytes of a library file (fil008) and of
-- its renditions (fil009). The row id is the storage key they point at.
CREATE TABLE files.fil012_file_blob (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	file_name VARCHAR(255) NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	content BYTEA NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE files.fil012_file_blob
ADD CONSTRAINT pk_fil012 PRIMARY KEY (id);
