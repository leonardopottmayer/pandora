-- 20261226120004-create-table-fil011-library-file-tag.up.sql

-- The tags of a library file.
CREATE TABLE files.fil011_library_file_tag (
	file_id uuid NOT NULL,
	tag_id uuid NOT NULL
);

ALTER TABLE files.fil011_library_file_tag
ADD CONSTRAINT pk_fil011 PRIMARY KEY (file_id, tag_id);

ALTER TABLE files.fil011_library_file_tag
ADD CONSTRAINT fk_fil011_file_id FOREIGN KEY (file_id)
REFERENCES files.fil008_library_file (id) ON DELETE CASCADE;

ALTER TABLE files.fil011_library_file_tag
ADD CONSTRAINT fk_fil011_tag_id FOREIGN KEY (tag_id)
REFERENCES files.fil010_tag (id) ON DELETE CASCADE;

CREATE INDEX ix_fil011_tag_id ON files.fil011_library_file_tag (tag_id);
