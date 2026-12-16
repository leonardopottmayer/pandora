-- 20261231120002-alter-fin024-add-curve-source.up.sql

-- Fixed income valued by its index curve (CDI, Selic, pre) is told apart from a market quote.
ALTER TABLE finances.fin024_position_valuation DROP CONSTRAINT ck_fin024_source;

ALTER TABLE finances.fin024_position_valuation
ADD CONSTRAINT ck_fin024_source CHECK (source IN ('manual', 'import', 'quote', 'curve'));
