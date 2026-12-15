-- 20261228120001-alter-fin017-add-library-file-id.down.sql

-- Rows added after the move have no file columns: the previous image cannot read them, so they go
-- (their files stay in the library).
DELETE FROM finances.fin017_attachment WHERE storage_key IS NULL;

ALTER TABLE finances.fin017_attachment ALTER COLUMN file_name SET NOT NULL;

ALTER TABLE finances.fin017_attachment ALTER COLUMN content_type SET NOT NULL;

ALTER TABLE finances.fin017_attachment ALTER COLUMN size_bytes SET NOT NULL;

ALTER TABLE finances.fin017_attachment ALTER COLUMN storage_backend SET NOT NULL;

ALTER TABLE finances.fin017_attachment ALTER COLUMN storage_key SET NOT NULL;

ALTER TABLE finances.fin017_attachment DROP COLUMN library_file_id;
