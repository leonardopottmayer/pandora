-- 20261231120000-create-table-fin026-market-price.up.sql

-- Market data for every user (quotes, part 2 of investments): a symbol's price or an index's daily rate
-- at a date, from one source. Fetched once and shared by everyone who holds the asset, so there is no
-- user_id. Indices (sgs) have no currency.
CREATE TABLE finances.fin026_market_price (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	source VARCHAR(20) NOT NULL,
	symbol VARCHAR(40) NOT NULL,
	currency VARCHAR(10) NULL,
	price_on DATE NOT NULL,
	value NUMERIC(24, 10) NOT NULL,
	fetched_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE finances.fin026_market_price
ADD CONSTRAINT pk_fin026 PRIMARY KEY (id);

ALTER TABLE finances.fin026_market_price
ADD CONSTRAINT ck_fin026_source CHECK (source IN ('brapi', 'coingecko', 'ptax', 'sgs'));

-- The same coin can be priced in two currencies; an index has none, and NULLS NOT DISTINCT keeps it unique too.
ALTER TABLE finances.fin026_market_price
ADD CONSTRAINT uq_fin026_source_symbol_currency_price_on UNIQUE NULLS NOT DISTINCT (source, symbol, currency, price_on);
