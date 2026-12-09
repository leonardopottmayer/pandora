-- 20261216120012-alter-wbd001-kind-picture.up.sql

-- A board can be a template (spec Q6 D2), and keeps the last picture the web took of it (D1): its bytes in
-- wbd004_file_blob, the document version it shows, when it was taken, and the board area it covers (board units),
-- so a frame can be cut out of it.

ALTER TABLE whiteboards.wbd001_board
	ADD COLUMN kind VARCHAR(20) NOT NULL DEFAULT 'board',
	ADD COLUMN picture_storage_backend VARCHAR(50) NULL,
	ADD COLUMN picture_storage_key VARCHAR(1024) NULL,
	ADD COLUMN picture_version INT NULL,
	ADD COLUMN picture_taken_at TIMESTAMPTZ NULL,
	ADD COLUMN picture_x DOUBLE PRECISION NULL,
	ADD COLUMN picture_y DOUBLE PRECISION NULL,
	ADD COLUMN picture_w DOUBLE PRECISION NULL,
	ADD COLUMN picture_h DOUBLE PRECISION NULL;

ALTER TABLE whiteboards.wbd001_board
ADD CONSTRAINT ck_wbd001_kind CHECK (kind IN ('board', 'template'));
