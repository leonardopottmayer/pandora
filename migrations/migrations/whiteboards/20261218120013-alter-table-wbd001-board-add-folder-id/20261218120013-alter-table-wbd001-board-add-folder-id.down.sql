-- 20261218120013-alter-table-wbd001-board-add-folder-id.down.sql

DROP INDEX IF EXISTS whiteboards.ix_wbd001_folder_id;

ALTER TABLE whiteboards.wbd001_board
DROP CONSTRAINT IF EXISTS fk_wbd001_folder;

ALTER TABLE whiteboards.wbd001_board
DROP COLUMN IF EXISTS folder_id;
