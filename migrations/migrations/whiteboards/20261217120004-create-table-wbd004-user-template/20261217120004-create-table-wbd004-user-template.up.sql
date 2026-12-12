-- 20261217120004-create-table-wbd004-user-template.up.sql

-- A template a user saved from a board. Built-in templates are not here: they ship in packs (wbd009, kind
-- template). The new-board gallery draws a preview of each from its document, so no picture is stored.

CREATE TABLE whiteboards.wbd004_user_template (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	document jsonb NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE whiteboards.wbd004_user_template
ADD CONSTRAINT pk_wbd004 PRIMARY KEY (id);

CREATE INDEX ix_wbd004_user_id ON whiteboards.wbd004_user_template (user_id);
