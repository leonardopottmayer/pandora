-- 20261210120004-alter-prj012-reason-custom.up.sql

-- The reason of the item's last state change, and its custom field values keyed by field id (prj007).
-- Existing items get no reason and no custom values.

ALTER TABLE projects.prj012_item
ADD COLUMN reason VARCHAR(60) NULL;

ALTER TABLE projects.prj012_item
ADD COLUMN custom jsonb NOT NULL DEFAULT '{}';
