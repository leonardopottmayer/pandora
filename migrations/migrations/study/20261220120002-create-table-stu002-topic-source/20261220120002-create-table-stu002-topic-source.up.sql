-- 20261220120002-create-table-stu002-topic-source.up.sql

-- A Notes folder or page a topic studies. Study keeps only the Notes ids; Notes owns the content.

CREATE TABLE study.stu002_topic_source (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	topic_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	notes_folder_id uuid NULL,
	notes_page_id uuid NULL,
	include_children BOOLEAN NOT NULL DEFAULT false,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE study.stu002_topic_source
ADD CONSTRAINT pk_stu002 PRIMARY KEY (id);

ALTER TABLE study.stu002_topic_source
ADD CONSTRAINT fk_stu002_topic_id FOREIGN KEY (topic_id) REFERENCES study.stu001_topic (id) ON DELETE CASCADE;

ALTER TABLE study.stu002_topic_source
ADD CONSTRAINT ck_stu002_kind CHECK (
	(kind = 'folder' AND notes_folder_id IS NOT NULL AND notes_page_id IS NULL)
	OR (kind = 'page' AND notes_page_id IS NOT NULL AND notes_folder_id IS NULL));

CREATE UNIQUE INDEX ux_stu002_topic_notes ON study.stu002_topic_source (topic_id, COALESCE(notes_folder_id, notes_page_id));
