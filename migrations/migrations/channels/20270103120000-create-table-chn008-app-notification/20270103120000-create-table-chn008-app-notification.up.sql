-- 20270103120000-create-table-chn008-app-notification.up.sql

-- The "in the app" channel: one row per notification shown in the bell. A plain notification is a
-- message; a long process (an import read by AI) is one row keyed by process_key that changes in place
-- (running -> done | failed) while its latest step is written over the body. Rows are kept as the
-- user's history; the user deletes one when they want.
CREATE TABLE channels.chn008_app_notification (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	category VARCHAR(100) NOT NULL,
	process_key VARCHAR(200) NULL,
	state VARCHAR(20) NULL,
	step INT NULL,
	steps INT NULL,
	title VARCHAR(300) NOT NULL,
	body TEXT NOT NULL DEFAULT '',
	link VARCHAR(500) NULL,
	read_at TIMESTAMPTZ NULL,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE channels.chn008_app_notification
ADD CONSTRAINT pk_chn008 PRIMARY KEY (id);

-- A process has a key and a state; a plain notification has neither.
ALTER TABLE channels.chn008_app_notification
ADD CONSTRAINT chk_chn008_state CHECK (
	(process_key IS NULL AND state IS NULL)
	OR (process_key IS NOT NULL AND state IN ('running', 'done', 'failed')));

-- The bell's list, newest first.
CREATE INDEX ix_chn008_user_created_at
ON channels.chn008_app_notification (user_id, created_at DESC);

-- The unread count.
CREATE INDEX ix_chn008_user_unread
ON channels.chn008_app_notification (user_id)
WHERE read_at IS NULL;

-- One row per process.
CREATE UNIQUE INDEX uq_chn008_user_process_key
ON channels.chn008_app_notification (user_id, process_key)
WHERE process_key IS NOT NULL;

-- Saved preferences predate the "app" channel: add it to every row that is not a deliberate mute, so
-- the bell gets every category it would have got with no row at all.
UPDATE channels.chn005_notification_preference
SET channels = array_append(channels, 'app')
WHERE cardinality(channels) > 0 AND NOT ('app' = ANY (channels));
