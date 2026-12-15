-- 20261220120005-create-table-stu005-review.up.sql

-- Every answer, append-only: only undone_at ever changes, and replays skip undone rows.

CREATE TABLE study.stu005_review (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	card_id uuid NOT NULL,
	reviewed_at TIMESTAMPTZ NOT NULL,
	rating VARCHAR(10) NOT NULL,
	grader_key VARCHAR(40) NOT NULL,
	answer VARCHAR(4000) NULL,
	suggested_rating VARCHAR(10) NULL,
	feedback TEXT NULL,
	duration_ms INTEGER NULL,
	scheduler_key VARCHAR(40) NOT NULL,
	due_before TIMESTAMPTZ NOT NULL,
	due_after TIMESTAMPTZ NOT NULL,
	undone_at TIMESTAMPTZ NULL
);

ALTER TABLE study.stu005_review
ADD CONSTRAINT pk_stu005 PRIMARY KEY (id);

ALTER TABLE study.stu005_review
ADD CONSTRAINT fk_stu005_card_id FOREIGN KEY (card_id) REFERENCES study.stu003_card (id) ON DELETE CASCADE;

ALTER TABLE study.stu005_review
ADD CONSTRAINT ck_stu005_rating CHECK (rating IN ('again', 'hard', 'good', 'easy')
	AND (suggested_rating IS NULL OR suggested_rating IN ('again', 'hard', 'good', 'easy')));

CREATE INDEX ix_stu005_card_reviewed_at ON study.stu005_review (card_id, reviewed_at);

CREATE INDEX ix_stu005_user_reviewed_at ON study.stu005_review (user_id, reviewed_at);
