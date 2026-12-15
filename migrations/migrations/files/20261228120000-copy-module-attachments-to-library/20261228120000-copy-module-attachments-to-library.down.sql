-- 20261228120000-copy-module-attachments-to-library.down.sql

-- Removes what the copy brought in (the module tables still hold it all). Files uploaded through a
-- module after the copy stay in the library; a module folder goes only when it is empty.
DELETE FROM files.fil008_library_file
WHERE id IN (
	SELECT id FROM finances.fin017_attachment
	UNION SELECT id FROM projects.prj023_attachment
	UNION SELECT id FROM whiteboards.wbd005_image
);

DELETE FROM files.fil012_file_blob
WHERE id IN (
	SELECT id FROM finances.fin018_file_blob
	UNION SELECT id FROM projects.prj024_file_blob
	UNION SELECT id FROM whiteboards.wbd006_file_blob
);

DELETE FROM files.fil007_library_folder m
WHERE m.module IN ('finances', 'projects', 'whiteboards')
	AND NOT EXISTS (SELECT 1 FROM files.fil008_library_file f WHERE f.folder_id = m.id)
	AND NOT EXISTS (SELECT 1 FROM files.fil007_library_folder c WHERE c.parent_id = m.id);
