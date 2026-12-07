-- 20261213120101-alter-prj016-filter-style-rules.up.sql

-- A board's filter (a query tree; null shows every card) and its style rules ([{ filter, color }]; the first
-- matching rule colors a card).

ALTER TABLE projects.prj016_board
ADD COLUMN filter jsonb NULL;

ALTER TABLE projects.prj016_board
ADD COLUMN style_rules jsonb NOT NULL DEFAULT '[]';
