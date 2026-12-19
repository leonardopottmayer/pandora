-- 20270104120000-alter-table-fil007-add-career-module.down.sql

ALTER TABLE files.fil007_library_folder
DROP CONSTRAINT chk_fil007_module;

ALTER TABLE files.fil007_library_folder
ADD CONSTRAINT chk_fil007_module
CHECK (module IS NULL OR module IN ('finances', 'notes', 'projects', 'whiteboards'));
