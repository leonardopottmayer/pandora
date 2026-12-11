-- 20261209120005-create-table-prj005-state.up.sql

-- A workflow state of an item type. Its category is fixed; reports, "open items" and the boards read the
-- category, so they work with any workflow.

CREATE TABLE projects.prj005_state (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	item_type_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	color CHAR(7) NOT NULL,
	category VARCHAR(20) NOT NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj005_state
ADD CONSTRAINT pk_prj005 PRIMARY KEY (id);

ALTER TABLE projects.prj005_state
ADD CONSTRAINT fk_prj005_item_type FOREIGN KEY (item_type_id) REFERENCES projects.prj004_item_type (id) ON DELETE CASCADE;

ALTER TABLE projects.prj005_state
ADD CONSTRAINT ck_prj005_category CHECK (category IN ('proposed', 'in-progress', 'resolved', 'completed', 'removed'));

CREATE INDEX ix_prj005_item_type_id ON projects.prj005_state (item_type_id);
