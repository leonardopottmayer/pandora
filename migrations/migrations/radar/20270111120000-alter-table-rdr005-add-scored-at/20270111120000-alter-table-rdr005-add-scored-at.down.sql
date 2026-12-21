-- 20270111120000-alter-table-rdr005-add-scored-at.down.sql

DROP INDEX IF EXISTS radar.ix_rdr005_user_quality;

DROP INDEX IF EXISTS radar.ix_rdr005_user_scored;

ALTER TABLE radar.rdr005_radar_item DROP COLUMN IF EXISTS quality_at;

ALTER TABLE radar.rdr005_radar_item DROP COLUMN IF EXISTS scored_at;
