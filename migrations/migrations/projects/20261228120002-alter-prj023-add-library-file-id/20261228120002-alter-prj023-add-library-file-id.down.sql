-- 20261228120002-alter-prj023-add-library-file-id.down.sql

-- Rows added after the move have no file columns: the previous image cannot read them, so they go
-- (their files stay in the library).
DELETE FROM projects.prj023_attachment WHERE storage_key IS NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN file_name SET NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN content_type SET NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN size_bytes SET NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN storage_backend SET NOT NULL;

ALTER TABLE projects.prj023_attachment ALTER COLUMN storage_key SET NOT NULL;

ALTER TABLE projects.prj023_attachment DROP COLUMN library_file_id;
