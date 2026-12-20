-- 20270113120000-create-table-rdr003-topic.down.sql

ALTER TABLE radar.rdr005_radar_item DROP CONSTRAINT IF EXISTS fk_rdr005_topic;

DROP TABLE radar.rdr003_topic;
