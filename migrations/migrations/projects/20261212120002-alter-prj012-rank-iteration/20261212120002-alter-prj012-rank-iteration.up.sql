-- 20261212120002-alter-prj012-rank-iteration.up.sql

-- The item's place in its backlog (a base-36 fractional rank, compared byte by byte) and its iteration. Existing
-- items get their number padded to six digits, a valid rank in the same order as the numbers.

ALTER TABLE projects.prj012_item
ADD COLUMN rank VARCHAR(64) COLLATE "C" NULL;

UPDATE projects.prj012_item
SET rank = lpad(number::text, 6, '0');

ALTER TABLE projects.prj012_item
ALTER COLUMN rank SET NOT NULL;

ALTER TABLE projects.prj012_item
ADD COLUMN iteration_id uuid NULL;

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_iteration FOREIGN KEY (iteration_id) REFERENCES projects.prj010_iteration (id) ON DELETE SET NULL;

CREATE INDEX ix_prj012_project_rank ON projects.prj012_item (project_id, rank);

CREATE INDEX ix_prj012_iteration_id ON projects.prj012_item (iteration_id);
