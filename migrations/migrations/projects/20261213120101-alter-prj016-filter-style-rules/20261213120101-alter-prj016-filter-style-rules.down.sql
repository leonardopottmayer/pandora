-- 20261213120101-alter-prj016-filter-style-rules.down.sql

ALTER TABLE projects.prj016_board
DROP COLUMN style_rules;

ALTER TABLE projects.prj016_board
DROP COLUMN filter;
