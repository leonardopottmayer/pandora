-- 20261220120001-create-table-stu001-topic.up.sql

-- What the user studies: its cards follow one review method (scheduler_key) with its parameters.

CREATE TABLE study.stu001_topic (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(80) NOT NULL,
	description VARCHAR(500) NULL,
	icon VARCHAR(50) NULL,
	color VARCHAR(20) NULL,
	scheduler_key VARCHAR(40) NOT NULL,
	scheduler_params JSONB NOT NULL DEFAULT '{}',
	new_cards_per_day INTEGER NOT NULL DEFAULT 10,
	reviews_per_day INTEGER NOT NULL DEFAULT 100,
	archived_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE study.stu001_topic
ADD CONSTRAINT pk_stu001 PRIMARY KEY (id);

ALTER TABLE study.stu001_topic
ADD CONSTRAINT ck_stu001_limits CHECK (new_cards_per_day >= 0 AND reviews_per_day >= 0);

CREATE INDEX ix_stu001_user_id ON study.stu001_topic (user_id);
