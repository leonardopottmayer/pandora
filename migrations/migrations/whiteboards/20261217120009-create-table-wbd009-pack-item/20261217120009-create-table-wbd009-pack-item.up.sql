-- 20261217120009-create-table-wbd009-pack-item.up.sql

-- What a pack holds. data is the item itself: an icon's SVG, a shape's SVG with its text area and connection points,
-- or a template's document. A board names an icon or shape as <pack key>:<item key>.

CREATE TABLE whiteboards.wbd009_pack_item (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	pack_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	key VARCHAR(100) NOT NULL,
	name VARCHAR(100) NOT NULL,
	-- Extra words the panel search matches.
	tags TEXT[] NOT NULL DEFAULT '{}',
	position INT NOT NULL DEFAULT 0,
	data jsonb NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE whiteboards.wbd009_pack_item
ADD CONSTRAINT pk_wbd009 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd009_pack_item
ADD CONSTRAINT fk_wbd009_pack FOREIGN KEY (pack_id) REFERENCES whiteboards.wbd008_pack (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd009_pack_item
ADD CONSTRAINT ck_wbd009_kind CHECK (kind IN ('icon', 'shape', 'template'));

ALTER TABLE whiteboards.wbd009_pack_item
ADD CONSTRAINT ck_wbd009_key CHECK (key ~ '^[a-z0-9]+([.-][a-z0-9]+)*$');

CREATE UNIQUE INDEX uq_wbd009_pack_kind_key ON whiteboards.wbd009_pack_item (pack_id, kind, key);
