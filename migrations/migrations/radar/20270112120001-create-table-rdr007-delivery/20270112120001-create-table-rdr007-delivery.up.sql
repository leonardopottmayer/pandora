-- 20270112120001-create-table-rdr007-delivery.up.sql

-- A digest (or, from R4, a briefing) a radar sent: which items went, so they never go twice, and when, so the
-- next one waits for its time. A run with nothing to send is recorded too, with no items, and sends nothing.

CREATE TABLE radar.rdr007_delivery (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	radar_id uuid NOT NULL,
	kind VARCHAR(10) NOT NULL,
	sent_at TIMESTAMPTZ NOT NULL,
	radar_item_ids uuid[] NOT NULL DEFAULT '{}',
	body jsonb NULL,
	correlation_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE radar.rdr007_delivery
ADD CONSTRAINT pk_rdr007 PRIMARY KEY (id);

ALTER TABLE radar.rdr007_delivery
ADD CONSTRAINT fk_rdr007_radar FOREIGN KEY (radar_id) REFERENCES radar.rdr001_radar (id) ON DELETE CASCADE;

ALTER TABLE radar.rdr007_delivery
ADD CONSTRAINT ck_rdr007_kind CHECK (kind IN ('digest', 'briefing'));

-- The last delivery of a kind per radar.
CREATE INDEX ix_rdr007_radar_kind_sent ON radar.rdr007_delivery (radar_id, kind, sent_at DESC);

-- The "now" queue: items of now sources not notified yet.
CREATE INDEX ix_rdr005_not_notified ON radar.rdr005_radar_item (created_at) WHERE notified_at IS NULL;
