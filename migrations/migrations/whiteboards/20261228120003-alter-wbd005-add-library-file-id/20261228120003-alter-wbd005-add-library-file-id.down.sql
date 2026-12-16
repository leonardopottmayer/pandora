-- 20261228120003-alter-wbd005-add-library-file-id.down.sql

-- Rows added after the move have no file columns: the previous image cannot read them, so they go
-- (their files stay in the library).
DELETE FROM whiteboards.wbd005_image WHERE storage_key IS NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN name SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN content_type SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN size_bytes SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN width SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN height SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN storage_backend SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN storage_key SET NOT NULL;

ALTER TABLE whiteboards.wbd005_image DROP COLUMN library_file_id;
