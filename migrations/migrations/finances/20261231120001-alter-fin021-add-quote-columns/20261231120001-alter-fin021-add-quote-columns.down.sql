-- 20261231120001-alter-fin021-add-quote-columns.down.sql

ALTER TABLE finances.fin021_asset DROP COLUMN quote_symbol;

ALTER TABLE finances.fin021_asset DROP COLUMN quote_source;
