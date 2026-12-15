-- 20261227120001-alter-nte010-drop-fk-media.down.sql

-- Rows for files uploaded after the move have no Notes media row and cannot be kept under the old key.
DELETE FROM notes.nte010_page_media pm
WHERE NOT EXISTS (SELECT 1 FROM notes.nte002_media m WHERE m.id = pm.media_id);

ALTER TABLE notes.nte010_page_media
ADD CONSTRAINT fk_nte010_media
FOREIGN KEY (media_id) REFERENCES notes.nte002_media (id);
