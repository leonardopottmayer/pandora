-- 20261228120003-alter-wbd005-add-library-file-id.up.sql

-- Step L3 of the library: the file now lives in Files (copied by 20261228120000 with this row's id),
-- so the row keeps only the reference. The file columns stop being written and are dropped later.
ALTER TABLE whiteboards.wbd005_image ADD COLUMN library_file_id uuid NULL;

UPDATE whiteboards.wbd005_image SET library_file_id = id;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN library_file_id SET NOT NULL;

CREATE INDEX ix_wbd005_library_file_id ON whiteboards.wbd005_image (library_file_id);

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN name DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN content_type DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN size_bytes DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN width DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN height DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN storage_backend DROP NOT NULL;

ALTER TABLE whiteboards.wbd005_image ALTER COLUMN storage_key DROP NOT NULL;
