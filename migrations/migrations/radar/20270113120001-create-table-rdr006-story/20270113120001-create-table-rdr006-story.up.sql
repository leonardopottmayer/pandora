-- 20270113120001-create-table-rdr006-story.up.sql

-- A news story (R4): the same news from several sources, grouped by the AI in radars with group_stories.
-- It shows once in the feed and the digest, with all its sources.

CREATE TABLE radar.rdr006_story (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	radar_id uuid NOT NULL,
	title VARCHAR(300) NOT NULL,
	first_seen_at TIMESTAMPTZ NOT NULL,
	last_seen_at TIMESTAMPTZ NOT NULL,
	item_count INTEGER NOT NULL DEFAULT 1
);

ALTER TABLE radar.rdr006_story
ADD CONSTRAINT pk_rdr006 PRIMARY KEY (id);

ALTER TABLE radar.rdr006_story
ADD CONSTRAINT fk_rdr006_radar FOREIGN KEY (radar_id) REFERENCES radar.rdr001_radar (id) ON DELETE CASCADE;

-- The stories a quality call may join: the radar's latest.
CREATE INDEX ix_rdr006_radar_last_seen ON radar.rdr006_story (radar_id, last_seen_at DESC);

ALTER TABLE radar.rdr005_radar_item
ADD CONSTRAINT fk_rdr005_story FOREIGN KEY (story_id) REFERENCES radar.rdr006_story (id) ON DELETE SET NULL;

CREATE INDEX ix_rdr005_story_id ON radar.rdr005_radar_item (story_id) WHERE story_id IS NOT NULL;
