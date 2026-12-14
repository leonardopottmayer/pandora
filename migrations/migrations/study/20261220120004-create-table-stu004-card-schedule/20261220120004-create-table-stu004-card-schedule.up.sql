-- 20261220120004-create-table-stu004-card-schedule.up.sql

-- A card's schedule under one review method: derived state, rebuilt by replaying stu005.

CREATE TABLE study.stu004_card_schedule (
	card_id uuid NOT NULL,
	scheduler_key VARCHAR(40) NOT NULL,
	user_id uuid NOT NULL,
	due_at TIMESTAMPTZ NOT NULL,
	data JSONB NOT NULL DEFAULT '{}',
	reps INTEGER NOT NULL DEFAULT 0,
	lapses INTEGER NOT NULL DEFAULT 0,
	last_reviewed_at TIMESTAMPTZ NULL
);

ALTER TABLE study.stu004_card_schedule
ADD CONSTRAINT pk_stu004 PRIMARY KEY (card_id, scheduler_key);

ALTER TABLE study.stu004_card_schedule
ADD CONSTRAINT fk_stu004_card_id FOREIGN KEY (card_id) REFERENCES study.stu003_card (id) ON DELETE CASCADE;
