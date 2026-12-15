-- 20261224120000-alter-stu001-add-parent-id.down.sql

DROP INDEX study.ix_stu001_parent_id;

ALTER TABLE study.stu001_topic
DROP CONSTRAINT fk_stu001_parent_id;

ALTER TABLE study.stu001_topic
DROP COLUMN parent_id;
