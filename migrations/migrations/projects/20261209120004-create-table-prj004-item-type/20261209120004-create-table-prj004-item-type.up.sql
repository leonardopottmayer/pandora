-- 20261209120004-create-table-prj004-item-type.up.sql

-- A work item type of a project (Epic, User Story, Bug...). allowed_parent_type_ids says which types may be
-- its parent; empty means it sits at the top.

CREATE TABLE projects.prj004_item_type (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	backlog_level_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	icon VARCHAR(40) NULL,
	color CHAR(7) NOT NULL,
	allowed_parent_type_ids uuid[] NOT NULL DEFAULT '{}',
	is_enabled BOOLEAN NOT NULL DEFAULT true,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj004_item_type
ADD CONSTRAINT pk_prj004 PRIMARY KEY (id);

ALTER TABLE projects.prj004_item_type
ADD CONSTRAINT fk_prj004_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj004_item_type
ADD CONSTRAINT fk_prj004_backlog_level FOREIGN KEY (backlog_level_id) REFERENCES projects.prj003_backlog_level (id);

CREATE INDEX ix_prj004_project_id ON projects.prj004_item_type (project_id);
