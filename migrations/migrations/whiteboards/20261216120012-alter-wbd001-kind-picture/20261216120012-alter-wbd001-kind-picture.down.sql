-- 20261216120012-alter-wbd001-kind-picture.down.sql

ALTER TABLE whiteboards.wbd001_board DROP CONSTRAINT ck_wbd001_kind;

ALTER TABLE whiteboards.wbd001_board
	DROP COLUMN kind,
	DROP COLUMN picture_storage_backend,
	DROP COLUMN picture_storage_key,
	DROP COLUMN picture_version,
	DROP COLUMN picture_taken_at,
	DROP COLUMN picture_x,
	DROP COLUMN picture_y,
	DROP COLUMN picture_w,
	DROP COLUMN picture_h;
