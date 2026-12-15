-- 20261220120003-create-table-stu003-card.up.sql

-- One card of a topic. content is shaped by kind (basic, multiple-choice, short-answer, explain);
-- grader_key null means the kind's default grader.

CREATE TABLE study.stu003_card (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	topic_id uuid NOT NULL,
	kind VARCHAR(40) NOT NULL,
	grader_key VARCHAR(40) NULL,
	content JSONB NOT NULL,
	origin VARCHAR(20) NOT NULL DEFAULT 'manual',
	status VARCHAR(20) NOT NULL DEFAULT 'active',
	source_page_id uuid NULL,
	source_page_version BIGINT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE study.stu003_card
ADD CONSTRAINT pk_stu003 PRIMARY KEY (id);

ALTER TABLE study.stu003_card
ADD CONSTRAINT fk_stu003_topic_id FOREIGN KEY (topic_id) REFERENCES study.stu001_topic (id) ON DELETE CASCADE;

ALTER TABLE study.stu003_card
ADD CONSTRAINT ck_stu003_origin CHECK (origin IN ('manual', 'ai'));

ALTER TABLE study.stu003_card
ADD CONSTRAINT ck_stu003_status CHECK (status IN ('draft', 'active', 'suspended', 'archived'));

CREATE INDEX ix_stu003_topic_id ON study.stu003_card (topic_id);

CREATE INDEX ix_stu003_user_status ON study.stu003_card (user_id, status);
