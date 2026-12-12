-- 20261218120011-alter-table-wbd009-pack-item-add-category.up.sql

-- A template's category in the new-board gallery; null for icons and shapes.

ALTER TABLE whiteboards.wbd009_pack_item
ADD COLUMN category VARCHAR(30) NULL;

ALTER TABLE whiteboards.wbd009_pack_item
ADD CONSTRAINT ck_wbd009_category CHECK (category IS NULL OR (kind = 'template' AND category IN ('flows', 'software', 'cloud', 'agile', 'workshops', 'research', 'strategy', 'presentations')));
