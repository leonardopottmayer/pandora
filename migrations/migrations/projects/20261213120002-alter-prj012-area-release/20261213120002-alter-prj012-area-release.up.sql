-- 20261213120002-alter-prj012-area-release.up.sql

-- The item's area and release; deleting either leaves the item without one.

ALTER TABLE projects.prj012_item
ADD COLUMN area_id uuid NULL;

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_area FOREIGN KEY (area_id) REFERENCES projects.prj009_area (id) ON DELETE SET NULL;

ALTER TABLE projects.prj012_item
ADD COLUMN release_id uuid NULL;

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_release FOREIGN KEY (release_id) REFERENCES projects.prj011_release (id) ON DELETE SET NULL;

CREATE INDEX ix_prj012_area_id ON projects.prj012_item (area_id);

CREATE INDEX ix_prj012_release_id ON projects.prj012_item (release_id);
