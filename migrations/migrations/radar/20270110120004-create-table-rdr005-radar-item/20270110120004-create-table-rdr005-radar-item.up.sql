-- 20270110120004-create-table-rdr005-radar-item.up.sql

-- An item in a radar: where it stands in the pipeline (new, filtered, scored, failed), its scores in this
-- radar and the user's marks. topic_id and story_id get their foreign keys with their tables (R4).

CREATE TABLE radar.rdr005_radar_item (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	radar_id uuid NOT NULL,
	item_id uuid NOT NULL,
	source_id uuid NULL,
	topic_id uuid NULL,
	story_id uuid NULL,
	status VARCHAR(10) NOT NULL DEFAULT 'new',
	filter_reason VARCHAR(60) NULL,
	relevance INTEGER NULL,
	quality INTEGER NULL,
	summary TEXT NULL,
	reason TEXT NULL,
	quality_reason TEXT NULL,
	tags TEXT[] NOT NULL DEFAULT '{}',
	must_have BOOLEAN NOT NULL DEFAULT false,
	discovery BOOLEAN NOT NULL DEFAULT false,
	feedback VARCHAR(4) NULL,
	saved BOOLEAN NOT NULL DEFAULT false,
	read_at TIMESTAMPTZ NULL,
	notified_at TIMESTAMPTZ NULL,
	digested_at TIMESTAMPTZ NULL,
	attempts INTEGER NOT NULL DEFAULT 0,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT pk_rdr005 PRIMARY KEY (id);

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT uq_rdr005_radar_item UNIQUE (radar_id, item_id);

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT fk_rdr005_radar FOREIGN KEY (radar_id) REFERENCES radar.rdr001_radar (id) ON DELETE CASCADE;

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT fk_rdr005_item FOREIGN KEY (item_id) REFERENCES radar.rdr004_item (id) ON DELETE CASCADE;

-- Unfollowing a source keeps its items in the feed.
ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT fk_rdr005_source FOREIGN KEY (source_id) REFERENCES radar.rdr002_source (id) ON DELETE SET NULL;

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT ck_rdr005_status CHECK (status IN ('new', 'filtered', 'scored', 'failed'));

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT ck_rdr005_feedback CHECK (feedback IN ('up', 'down'));

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT ck_rdr005_scores CHECK (relevance BETWEEN 0 AND 100 AND quality BETWEEN 0 AND 100);

-- The feed, newest first.
CREATE INDEX ix_rdr005_radar_created ON radar.rdr005_radar_item (radar_id, created_at DESC);

CREATE INDEX ix_rdr005_user_created ON radar.rdr005_radar_item (user_id, created_at DESC);

-- The scoring queue.
CREATE INDEX ix_rdr005_new ON radar.rdr005_radar_item (status) WHERE status = 'new';
