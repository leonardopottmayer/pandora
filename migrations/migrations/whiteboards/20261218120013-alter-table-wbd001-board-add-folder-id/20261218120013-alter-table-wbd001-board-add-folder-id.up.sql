-- 20261218120013-alter-table-wbd001-board-add-folder-id.up.sql

-- The folder a board sits in (wbd011); null at the root.

ALTER TABLE whiteboards.wbd001_board
ADD COLUMN folder_id uuid NULL;

ALTER TABLE whiteboards.wbd001_board
ADD CONSTRAINT fk_wbd001_folder FOREIGN KEY (folder_id) REFERENCES whiteboards.wbd011_folder (id) ON DELETE SET NULL;

CREATE INDEX ix_wbd001_folder_id ON whiteboards.wbd001_board (folder_id);
