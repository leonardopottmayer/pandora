-- 20270110120001-create-table-rdr001-radar.up.sql

-- A radar: a set of followed sources and search topics with its own interest profile, thresholds and
-- digest (D2). Archived instead of deleted, so its items keep their radar.

CREATE TABLE radar.rdr001_radar (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	icon VARCHAR(30) NULL,
	color CHAR(7) NULL,
	position INTEGER NOT NULL DEFAULT 0,
	interest_profile VARCHAR(2000) NULL,
	must_have TEXT[] NOT NULL DEFAULT '{}',
	blocked TEXT[] NOT NULL DEFAULT '{}',
	min_relevance INTEGER NOT NULL DEFAULT 60,
	min_quality INTEGER NOT NULL DEFAULT 60,
	group_stories BOOLEAN NOT NULL DEFAULT false,
	briefing BOOLEAN NOT NULL DEFAULT false,
	digest_frequency VARCHAR(10) NOT NULL DEFAULT 'daily',
	digest_time TIME NOT NULL DEFAULT '08:00',
	digest_weekday SMALLINT NOT NULL DEFAULT 1,
	digest_max_items INTEGER NOT NULL DEFAULT 10,
	discovery_share INTEGER NOT NULL DEFAULT 0,
	archived_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE radar.rdr001_radar
ADD CONSTRAINT pk_rdr001 PRIMARY KEY (id);

ALTER TABLE radar.rdr001_radar
ADD CONSTRAINT ck_rdr001_digest_frequency CHECK (digest_frequency IN ('daily', 'weekly', 'off'));

ALTER TABLE radar.rdr001_radar
ADD CONSTRAINT ck_rdr001_ranges CHECK (
	min_relevance BETWEEN 0 AND 100 AND min_quality BETWEEN 0 AND 100 AND digest_weekday BETWEEN 0 AND 6
	AND digest_max_items BETWEEN 1 AND 50 AND discovery_share BETWEEN 0 AND 50);

CREATE INDEX ix_rdr001_user_id ON radar.rdr001_radar (user_id);
