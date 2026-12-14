-- 20261222120001-create-table-stu006-source-page.up.sql

-- Per topic and Notes page, the page version the user last generated cards from or marked as seen.
-- A newer current version shows the page as changed.

CREATE TABLE study.stu006_source_page (
	topic_id uuid NOT NULL,
	page_id uuid NOT NULL,
	user_id uuid NOT NULL,
	version_seen BIGINT NOT NULL,
	last_generated_at TIMESTAMPTZ NULL
);

ALTER TABLE study.stu006_source_page
ADD CONSTRAINT pk_stu006 PRIMARY KEY (topic_id, page_id);

ALTER TABLE study.stu006_source_page
ADD CONSTRAINT fk_stu006_topic_id FOREIGN KEY (topic_id) REFERENCES study.stu001_topic (id) ON DELETE CASCADE;
