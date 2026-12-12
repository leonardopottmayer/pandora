-- 20261217120005-create-table-wbd005-image.up.sql

-- An image uploaded to a board. It belongs to the user, so any of their boards can show it; board_id only records
-- where it was uploaded. The original's bytes and, for an image over 1024 px, a WebP preview live in the module's
-- IFileStorage (wbd006_file_blob), located by (storage_backend, storage_key).

CREATE TABLE whiteboards.wbd005_image (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	board_id uuid NULL,
	name VARCHAR(255) NOT NULL,
	content_type VARCHAR(255) NOT NULL,
	size_bytes BIGINT NOT NULL,
	-- Upright, after the EXIF orientation.
	width INT NOT NULL,
	height INT NOT NULL,
	storage_backend VARCHAR(50) NOT NULL,
	storage_key VARCHAR(1024) NOT NULL,
	-- NULL when the original is small enough to be its own preview.
	preview_storage_backend VARCHAR(50) NULL,
	preview_storage_key VARCHAR(1024) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd005_image
ADD CONSTRAINT pk_wbd005 PRIMARY KEY (id);

-- Images are scoped to the uploader: another user's id answers 404.
CREATE INDEX ix_wbd005_user_id ON whiteboards.wbd005_image (user_id);
