-- 20261212120002-alter-prj012-rank-iteration.down.sql

DROP INDEX projects.ix_prj012_iteration_id;

DROP INDEX projects.ix_prj012_project_rank;

ALTER TABLE projects.prj012_item
DROP COLUMN iteration_id;

ALTER TABLE projects.prj012_item
DROP COLUMN rank;
