-- 20270110120002-create-table-rdr002-source.up.sql

-- A followed source: a plugin (rss, youtube, medium, github-releases, reddit, ...) with its config, its
-- cheap filter and how its items are delivered. After 5 failures in a row it is paused (spec §3.3).

CREATE TABLE radar.rdr002_source (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	radar_id uuid NOT NULL,
	plugin VARCHAR(30) NOT NULL,
	name VARCHAR(120) NOT NULL,
	icon_url TEXT NULL,
	config JSONB NOT NULL DEFAULT '{}',
	filters JSONB NOT NULL DEFAULT '{}',
	delivery VARCHAR(10) NOT NULL DEFAULT 'digest',
	interval_minutes INTEGER NOT NULL DEFAULT 60,
	status VARCHAR(10) NOT NULL DEFAULT 'active',
	fetch_state JSONB NULL,
	last_fetched_at TIMESTAMPTZ NULL,
	last_error TEXT NULL,
	failure_count INTEGER NOT NULL DEFAULT 0,
	first_fetched_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE radar.rdr002_source
ADD CONSTRAINT pk_rdr002 PRIMARY KEY (id);

ALTER TABLE radar.rdr002_source
ADD CONSTRAINT fk_rdr002_radar FOREIGN KEY (radar_id) REFERENCES radar.rdr001_radar (id) ON DELETE CASCADE;

ALTER TABLE radar.rdr002_source
ADD CONSTRAINT ck_rdr002_delivery CHECK (delivery IN ('now', 'digest', 'feed'));

ALTER TABLE radar.rdr002_source
ADD CONSTRAINT ck_rdr002_status CHECK (status IN ('active', 'paused', 'failing'));

ALTER TABLE radar.rdr002_source
ADD CONSTRAINT ck_rdr002_interval CHECK (interval_minutes BETWEEN 15 AND 1440);

CREATE INDEX ix_rdr002_user_radar ON radar.rdr002_source (user_id, radar_id);

-- The fetch job's due list.
CREATE INDEX ix_rdr002_due ON radar.rdr002_source (status, last_fetched_at);
