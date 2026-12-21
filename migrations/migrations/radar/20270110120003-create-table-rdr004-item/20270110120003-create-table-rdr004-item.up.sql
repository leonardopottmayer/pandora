-- 20270110120003-create-table-rdr004-item.up.sql

-- A fetched item, stored once per user and deduplicated by the hash of its canonical URL (spec §3.3).
-- The radars it is in are rdr005 rows. content is the full text, cleared after ContentRetentionDays.

CREATE TABLE radar.rdr004_item (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	plugin VARCHAR(30) NOT NULL,
	external_id VARCHAR(500) NOT NULL,
	url TEXT NOT NULL,
	url_hash CHAR(64) NOT NULL,
	title VARCHAR(500) NOT NULL,
	author VARCHAR(200) NULL,
	published_at TIMESTAMPTZ NULL,
	excerpt VARCHAR(1000) NULL,
	content TEXT NULL,
	content_fetched_at TIMESTAMPTZ NULL,
	thumbnail_url TEXT NULL,
	extra JSONB NOT NULL DEFAULT '{}',
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE radar.rdr004_item
ADD CONSTRAINT pk_rdr004 PRIMARY KEY (id);

ALTER TABLE radar.rdr004_item
ADD CONSTRAINT uq_rdr004_user_url_hash UNIQUE (user_id, url_hash);
