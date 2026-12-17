-- 20261230120000-create-table-fin029-preferences.up.sql

-- What a user prefers about Finances itself, one row per user. No row means the defaults.
-- read_receipts_with_ai: read a queued receipt or invoice with the user's AI provider as soon as it arrives.
CREATE TABLE finances.fin029_preferences (
	user_id uuid NOT NULL,
	read_receipts_with_ai BOOLEAN NOT NULL DEFAULT false,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE finances.fin029_preferences
ADD CONSTRAINT pk_fin029 PRIMARY KEY (user_id);
