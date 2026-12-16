-- 20261226120001-create-table-fil008-library-file.up.sql

-- A file Pandora keeps. The bytes live in an IFileStorage backend (fil012 today); storage_backend and
-- storage_key locate them, so a bucket backend can come later without touching these rows. name is what
-- the library shows and can be renamed; original_file_name stays the name of a download. fingerprint is
-- the catalog's (size + SHA-256 of the first and last 64 KiB), so a copy on disk is recognized.
CREATE TABLE files.fil008_library_file (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	folder_id uuid NULL,
	name VARCHAR(255) NOT NULL,
	original_file_name VARCHAR(255) NOT NULL,
	extension VARCHAR(50) NULL,
	content_type VARCHAR(255) NOT NULL,
	category VARCHAR(20) NOT NULL,
	size_bytes BIGINT NOT NULL,
	fingerprint CHAR(64) NOT NULL,
	width INT NULL,
	height INT NULL,
	storage_backend VARCHAR(50) NOT NULL,
	storage_key VARCHAR(1024) NOT NULL,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE files.fil008_library_file
ADD CONSTRAINT pk_fil008 PRIMARY KEY (id);

ALTER TABLE files.fil008_library_file
ADD CONSTRAINT fk_fil008_folder_id FOREIGN KEY (folder_id)
REFERENCES files.fil007_library_folder (id);

ALTER TABLE files.fil008_library_file
ADD CONSTRAINT chk_fil008_category
CHECK (category IN ('video', 'audio', 'image', 'document', 'ebook', 'archive', 'code', 'other'));

CREATE INDEX ix_fil008_user_folder ON files.fil008_library_file (user_id, folder_id);

CREATE INDEX ix_fil008_user_fingerprint ON files.fil008_library_file (user_id, fingerprint);

CREATE INDEX ix_fil008_name_trgm ON files.fil008_library_file USING gin (name gin_trgm_ops);
