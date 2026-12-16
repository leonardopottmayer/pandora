-- 20261228120002-alter-prj023-add-library-file-id.up.sql

-- Step L3 of the library: the file now lives in Files (copied by 20261228120000 with this row's id),
-- so the row keeps only the reference. The file columns stop being written and are dropped later.
ALTER TABLE projects.prj023_attachment ADD COLUMN library_file_id uuid NULL;

UPDATE projects.prj023_attachment SET library_file_id = id;

ALTER TABLE projects.prj023_attachment ALTER COLUMN library_file_id SET NOT NULL;

CREATE INDEX ix_prj023_library_file_id ON projects.prj023_attachment (library_file_id);

ALTER TABLE projects.prj023_attachment ALTER COLUMN file_name DROP NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN content_type DROP NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN size_bytes DROP NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN storage_backend DROP NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN storage_key DROP NOT NULL;
