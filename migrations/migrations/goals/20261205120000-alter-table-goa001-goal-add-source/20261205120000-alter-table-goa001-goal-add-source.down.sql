-- 20261205120000-alter-table-goa001-goal-add-source.down.sql

ALTER TABLE goals.goa001_goal
DROP CONSTRAINT ck_goa001_source,
DROP COLUMN currency,
DROP COLUMN source_ref,
DROP COLUMN source;
