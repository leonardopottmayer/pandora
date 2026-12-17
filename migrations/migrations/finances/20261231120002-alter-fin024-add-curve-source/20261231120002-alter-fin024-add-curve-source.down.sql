-- 20261231120002-alter-fin024-add-curve-source.down.sql

-- Generated values come back on the next run; the previous image cannot read curve rows.
DELETE FROM finances.fin024_position_valuation WHERE source = 'curve';

ALTER TABLE finances.fin024_position_valuation DROP CONSTRAINT ck_fin024_source;

ALTER TABLE finances.fin024_position_valuation
ADD CONSTRAINT ck_fin024_source CHECK (source IN ('manual', 'import', 'quote'));
