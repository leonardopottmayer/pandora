-- 20261210120004-alter-prj012-reason-custom.down.sql

ALTER TABLE projects.prj012_item
DROP COLUMN custom;

ALTER TABLE projects.prj012_item
DROP COLUMN reason;
