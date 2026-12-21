-- 20270113120000-create-table-rdr003-topic.up.sql

-- A search topic (R4): a query run in several search plugins (youtube, reddit, google-news, hacker-news) every
-- interval, its items linked to the radar like a source's. fetch_state holds each plugin's state.

CREATE TABLE radar.rdr003_topic (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	radar_id uuid NOT NULL,
	query VARCHAR(200) NOT NULL,
	language VARCHAR(10) NULL,
	plugins TEXT[] NOT NULL DEFAULT '{}',
	filters jsonb NOT NULL DEFAULT '{}',
	delivery VARCHAR(10) NOT NULL DEFAULT 'digest',
	interval_minutes INTEGER NOT NULL DEFAULT 180,
	status VARCHAR(10) NOT NULL DEFAULT 'active',
	fetch_state jsonb NULL,
	last_fetched_at TIMESTAMPTZ NULL,
	last_error TEXT NULL,
	failure_count INTEGER NOT NULL DEFAULT 0,
	first_fetched_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE radar.rdr003_topic
ADD CONSTRAINT pk_rdr003 PRIMARY KEY (id);

ALTER TABLE radar.rdr003_topic
ADD CONSTRAINT fk_rdr003_radar FOREIGN KEY (radar_id) REFERENCES radar.rdr001_radar (id) ON DELETE CASCADE;

ALTER TABLE radar.rdr003_topic
ADD CONSTRAINT ck_rdr003_delivery CHECK (delivery IN ('now', 'digest', 'feed'));

ALTER TABLE radar.rdr003_topic
ADD CONSTRAINT ck_rdr003_status CHECK (status IN ('active', 'paused', 'failing'));

ALTER TABLE radar.rdr003_topic
ADD CONSTRAINT ck_rdr003_interval CHECK (interval_minutes BETWEEN 60 AND 1440);

CREATE INDEX ix_rdr003_radar_id ON radar.rdr003_topic (radar_id);

-- The fetch job's due list.
CREATE INDEX ix_rdr003_status_last_fetched ON radar.rdr003_topic (status, last_fetched_at);

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT fk_rdr005_topic FOREIGN KEY (topic_id) REFERENCES radar.rdr003_topic (id) ON DELETE SET NULL;
