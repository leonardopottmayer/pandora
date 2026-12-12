-- 20261218120011-alter-table-wbd009-pack-item-add-category.down.sql

ALTER TABLE whiteboards.wbd009_pack_item
DROP CONSTRAINT IF EXISTS ck_wbd009_category;

ALTER TABLE whiteboards.wbd009_pack_item
DROP COLUMN IF EXISTS category;
