-- 20261223120000-create-table-stu007-settings.up.sql

-- Per user: the daily reminder (local time, zone from Identity) and the limits a new topic starts with.
-- No row means the defaults: reminder off at 08:00, 10 new cards and 100 reviews a day.

CREATE TABLE study.stu007_settings (
	user_id uuid NOT NULL,
	reminder_enabled BOOLEAN NOT NULL DEFAULT false,
	reminder_time TIME NOT NULL DEFAULT '08:00',
	default_new_cards_per_day INTEGER NOT NULL DEFAULT 10,
	default_reviews_per_day INTEGER NOT NULL DEFAULT 100,
	last_reminded_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE study.stu007_settings
ADD CONSTRAINT pk_stu007 PRIMARY KEY (user_id);

ALTER TABLE study.stu007_settings
ADD CONSTRAINT ck_stu007_limits CHECK (default_new_cards_per_day >= 0 AND default_reviews_per_day >= 0);
