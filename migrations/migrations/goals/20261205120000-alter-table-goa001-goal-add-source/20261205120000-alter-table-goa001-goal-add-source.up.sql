-- 20261205120000-alter-table-goa001-goal-add-source.up.sql

-- G2: a goal may follow a Finances figure instead of entries (GO-10). source_ref is the budget's category
-- or the account; currency is the source's. A budget goal has no rows in goa002, and no goal with a source
-- has rows in goa003.

ALTER TABLE goals.goa001_goal
ADD COLUMN source VARCHAR(20) NOT NULL DEFAULT 'manual',
ADD COLUMN source_ref uuid NULL,
ADD COLUMN currency CHAR(3) NULL;

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_source CHECK (
	(source = 'manual' AND source_ref IS NULL AND currency IS NULL)
	OR (source IN ('budget', 'balance') AND source_ref IS NOT NULL AND currency IS NOT NULL)
	OR (source = 'contributions' AND source_ref IS NULL AND currency IS NOT NULL));
