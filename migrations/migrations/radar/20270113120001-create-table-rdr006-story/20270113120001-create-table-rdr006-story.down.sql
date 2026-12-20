-- 20270113120001-create-table-rdr006-story.down.sql

DROP INDEX IF EXISTS radar.ix_rdr005_story_id;

ALTER TABLE radar.rdr005_radar_item DROP CONSTRAINT IF EXISTS fk_rdr005_story;

DROP TABLE radar.rdr006_story;
