-- 20261227120001-alter-nte010-drop-fk-media.up.sql

-- A page's media are library files now (files.fil008_library_file, same ids): the Notes media table
-- no longer holds every id a page can show. Files keeps a file a page uses from being deleted.
ALTER TABLE notes.nte010_page_media
DROP CONSTRAINT fk_nte010_media;
