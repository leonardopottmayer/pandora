-- 20261231120001-alter-fin021-add-quote-columns.up.sql

-- Whether and where an asset is quoted. NULL source = not quoted (reported by hand, as before).
ALTER TABLE finances.fin021_asset ADD COLUMN quote_source VARCHAR(20) NULL;

ALTER TABLE finances.fin021_asset ADD COLUMN quote_symbol VARCHAR(40) NULL;

ALTER TABLE finances.fin021_asset
ADD CONSTRAINT ck_fin021_quote_source CHECK (quote_source IN ('brapi', 'coingecko', 'ptax'));

ALTER TABLE finances.fin021_asset
ADD CONSTRAINT ck_fin021_quote_symbol CHECK ((quote_source IS NULL) = (quote_symbol IS NULL));

-- Existing assets get their class's default, like new ones: B3 tickers to brapi, coins to CoinGecko
-- (its id, e.g. bitcoin), a currency held in reais to the PTAX. The user can switch any of them off.
UPDATE finances.fin021_asset a
SET quote_source = 'brapi', quote_symbol = a.code
FROM finances.fin020_system_asset_class c
WHERE c.id = a.system_asset_class_id AND c.code IN ('stock', 'fii', 'etf', 'bdr') AND a.code IS NOT NULL;

UPDATE finances.fin021_asset a
SET quote_source = 'coingecko',
	quote_symbol = CASE a.code
		WHEN 'BTC' THEN 'bitcoin'
		WHEN 'ETH' THEN 'ethereum'
		WHEN 'SOL' THEN 'solana'
		WHEN 'USDT' THEN 'tether'
		WHEN 'USDC' THEN 'usd-coin'
		ELSE left(lower(replace(trim(a.name), ' ', '-')), 40)
	END
FROM finances.fin020_system_asset_class c
WHERE c.id = a.system_asset_class_id AND c.code = 'crypto';

UPDATE finances.fin021_asset a
SET quote_source = 'ptax', quote_symbol = a.code
FROM finances.fin020_system_asset_class c
WHERE c.id = a.system_asset_class_id AND c.code = 'currency' AND a.code IS NOT NULL AND a.currency = 'BRL';
