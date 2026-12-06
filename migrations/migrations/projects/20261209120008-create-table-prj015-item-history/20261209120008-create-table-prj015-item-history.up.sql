-- 20261209120008-create-table-prj015-item-history.up.sql

-- One revision of an item: every field that changed, with its old and new value, who and when.
-- changes is [{ "field", "old", "new" }].

CREATE TABLE projects.prj015_item_history (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	item_id uuid NOT NULL,
	changed_by uuid NOT NULL,
	changed_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	changes JSONB NOT NULL
);

ALTER TABLE projects.prj015_item_history
ADD CONSTRAINT pk_prj015 PRIMARY KEY (id);

ALTER TABLE projects.prj015_item_history
ADD CONSTRAINT fk_prj015_item FOREIGN KEY (item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

CREATE INDEX ix_prj015_item_id ON projects.prj015_item_history (item_id);
