-- 20261226120002-create-table-fil009-library-rendition.up.sql

-- A smaller version of a library file, made by the library (today only the thumbnail of an image).
CREATE TABLE files.fil009_library_rendition (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	file_id uuid NOT NULL,
	purpose VARCHAR(20) NOT NULL,
	width INT NOT NULL,
	height INT NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	storage_backend VARCHAR(50) NOT NULL,
	storage_key VARCHAR(1024) NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE files.fil009_library_rendition
ADD CONSTRAINT pk_fil009 PRIMARY KEY (id);

ALTER TABLE files.fil009_library_rendition
ADD CONSTRAINT fk_fil009_file_id FOREIGN KEY (file_id)
REFERENCES files.fil008_library_file (id) ON DELETE CASCADE;

ALTER TABLE files.fil009_library_rendition
ADD CONSTRAINT chk_fil009_purpose
CHECK (purpose IN ('thumbnail'));

CREATE UNIQUE INDEX uq_fil009_file_purpose ON files.fil009_library_rendition (file_id, purpose);
