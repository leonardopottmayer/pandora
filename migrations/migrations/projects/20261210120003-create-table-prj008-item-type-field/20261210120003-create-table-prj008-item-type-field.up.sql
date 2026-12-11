-- 20261210120003-create-table-prj008-item-type-field.up.sql

-- A custom field on an item type: whether the type requires it, the value a new item starts with, and its
-- place on the type's form.

CREATE TABLE projects.prj008_item_type_field (
	item_type_id uuid NOT NULL,
	field_id uuid NOT NULL,
	is_required BOOLEAN NOT NULL,
	default_value jsonb NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj008_item_type_field
ADD CONSTRAINT pk_prj008 PRIMARY KEY (item_type_id, field_id);

ALTER TABLE projects.prj008_item_type_field
ADD CONSTRAINT fk_prj008_item_type FOREIGN KEY (item_type_id) REFERENCES projects.prj004_item_type (id) ON DELETE CASCADE;

ALTER TABLE projects.prj008_item_type_field
ADD CONSTRAINT fk_prj008_field FOREIGN KEY (field_id) REFERENCES projects.prj007_field (id) ON DELETE CASCADE;

CREATE INDEX ix_prj008_field_id ON projects.prj008_item_type_field (field_id);
