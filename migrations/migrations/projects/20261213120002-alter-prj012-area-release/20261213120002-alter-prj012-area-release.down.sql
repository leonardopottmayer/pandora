-- 20261213120002-alter-prj012-area-release.down.sql

DROP INDEX projects.ix_prj012_release_id;

DROP INDEX projects.ix_prj012_area_id;

ALTER TABLE projects.prj012_item
DROP COLUMN release_id;

ALTER TABLE projects.prj012_item
DROP COLUMN area_id;
