-- 20270104120000-alter-table-fil007-add-career-module.up.sql

-- Career stores the files it imports in its own library folder.

ALTER TABLE files.fil007_library_folder
DROP CONSTRAINT chk_fil007_module;

ALTER TABLE files.fil007_library_folder
ADD CONSTRAINT chk_fil007_module
CHECK (module IS NULL OR module IN ('finances', 'notes', 'projects', 'whiteboards', 'career'));
