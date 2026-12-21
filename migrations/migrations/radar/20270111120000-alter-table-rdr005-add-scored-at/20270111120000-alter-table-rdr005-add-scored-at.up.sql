-- 20270111120000-alter-table-rdr005-add-scored-at.up.sql

-- When each AI step ran on the item, so the daily limits count what a user spent today and the queues
-- leave old items alone.

ALTER TABLE radar.rdr005_radar_item ADD COLUMN scored_at TIMESTAMPTZ NULL;

ALTER TABLE radar.rdr005_radar_item ADD COLUMN quality_at TIMESTAMPTZ NULL;

-- The daily limits.
CREATE INDEX ix_rdr005_user_scored ON radar.rdr005_radar_item (user_id, scored_at) WHERE scored_at IS NOT NULL;

CREATE INDEX ix_rdr005_user_quality ON radar.rdr005_radar_item (user_id, quality_at) WHERE quality_at IS NOT NULL;
