-- 20261202120000-create-table-fin027-chart-view.up.sql
-- How each user wants the chart cards drawn: the chart type picked in a card's switcher and whether a
-- page's band of cards is collapsed. One row per user and card; the charts themselves are computed from
-- the ledger, so nothing else is stored.

CREATE TABLE finances.fin027_chart_view (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	card_key VARCHAR(40) NOT NULL,
	view VARCHAR(20) NULL,
	collapsed BOOLEAN NULL,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE finances.fin027_chart_view
ADD CONSTRAINT pk_fin027 PRIMARY KEY (id);

ALTER TABLE finances.fin027_chart_view
ADD CONSTRAINT uq_fin027_user_card_key UNIQUE (user_id, card_key);
