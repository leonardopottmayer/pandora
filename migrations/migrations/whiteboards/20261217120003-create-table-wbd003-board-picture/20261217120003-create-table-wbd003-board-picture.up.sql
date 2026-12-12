-- 20261217120003-create-table-wbd003-board-picture.up.sql

-- The last picture the web took of a board, so agents can see it. Its bytes live in the module's IFileStorage
-- (wbd006_file_blob), located by (storage_backend, storage_key); deleting the board deletes this row and the backend
-- deletes the bytes. document_version is the save the picture shows; x, y, w, h the board area it covers (board
-- units), so a frame can be cut out of it. A board never opened in the web has no row.

CREATE TABLE whiteboards.wbd003_board_picture (
	board_id uuid NOT NULL,
	storage_backend VARCHAR(50) NOT NULL,
	storage_key VARCHAR(1024) NOT NULL,
	document_version INT NOT NULL,
	x DOUBLE PRECISION NOT NULL,
	y DOUBLE PRECISION NOT NULL,
	w DOUBLE PRECISION NOT NULL,
	h DOUBLE PRECISION NOT NULL,
	taken_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE whiteboards.wbd003_board_picture
ADD CONSTRAINT pk_wbd003 PRIMARY KEY (board_id);

ALTER TABLE whiteboards.wbd003_board_picture
ADD CONSTRAINT fk_wbd003_board FOREIGN KEY (board_id) REFERENCES whiteboards.wbd001_board (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd003_board_picture
ADD CONSTRAINT ck_wbd003_area CHECK (w > 0 AND h > 0);
