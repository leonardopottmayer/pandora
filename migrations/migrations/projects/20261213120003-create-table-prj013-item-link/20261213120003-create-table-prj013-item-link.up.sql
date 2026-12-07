-- 20261213120003-create-table-prj013-item-link.up.sql

-- A link between two items of a project. Directed kinds read from the source (A blocks B); related is stored once,
-- in either direction (checked by the app).

CREATE TABLE projects.prj013_item_link (
	from_item_id uuid NOT NULL,
	to_item_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	created_by uuid NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj013_item_link
ADD CONSTRAINT pk_prj013 PRIMARY KEY (from_item_id, to_item_id, kind);

ALTER TABLE projects.prj013_item_link
ADD CONSTRAINT fk_prj013_from FOREIGN KEY (from_item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

ALTER TABLE projects.prj013_item_link
ADD CONSTRAINT fk_prj013_to FOREIGN KEY (to_item_id) REFERENCES projects.prj012_item (id) ON DELETE CASCADE;

ALTER TABLE projects.prj013_item_link
ADD CONSTRAINT ck_prj013_kind CHECK (kind IN ('related', 'blocks', 'duplicates', 'predecessor'));

ALTER TABLE projects.prj013_item_link
ADD CONSTRAINT ck_prj013_not_self CHECK (from_item_id <> to_item_id);

CREATE INDEX ix_prj013_to_item_id ON projects.prj013_item_link (to_item_id);
