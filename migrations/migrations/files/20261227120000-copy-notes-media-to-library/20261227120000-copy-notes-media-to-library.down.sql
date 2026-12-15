-- 20261227120000-copy-notes-media-to-library.down.sql

-- Removes what the copy brought in (the Notes tables still hold it all). Files and folders created in
-- the library after the copy stay: the ones inside a copied folder move to the Notes module folder,
-- which is kept while it holds anything.
DELETE FROM files.fil008_library_file WHERE id IN (SELECT id FROM notes.nte002_media);

DELETE FROM files.fil012_file_blob WHERE id IN (SELECT id FROM notes.nte003_file_blob);

UPDATE files.fil008_library_file f
SET folder_id = m.id
FROM files.fil007_library_folder m
WHERE m.user_id = f.user_id AND m.module = 'notes'
	AND f.folder_id IN (SELECT id FROM notes.nte008_media_folder);

UPDATE files.fil007_library_folder f
SET parent_id = CASE WHEN f.id IN (SELECT id FROM notes.nte008_media_folder) THEN NULL ELSE m.id END
FROM files.fil007_library_folder m
WHERE m.user_id = f.user_id AND m.module = 'notes'
	AND f.parent_id IN (SELECT id FROM notes.nte008_media_folder);

DELETE FROM files.fil007_library_folder WHERE id IN (SELECT id FROM notes.nte008_media_folder);

DELETE FROM files.fil007_library_folder m
WHERE m.module = 'notes'
	AND NOT EXISTS (SELECT 1 FROM files.fil008_library_file f WHERE f.folder_id = m.id)
	AND NOT EXISTS (SELECT 1 FROM files.fil007_library_folder c WHERE c.parent_id = m.id);
