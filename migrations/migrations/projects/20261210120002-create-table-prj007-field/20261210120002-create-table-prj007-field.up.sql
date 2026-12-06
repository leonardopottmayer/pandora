-- 20261210120002-create-table-prj007-field.up.sql

-- A custom field of a project. Its values live in prj012_item.custom, keyed by the field's id, so renaming
-- a field touches one row. The type never changes after creation; config holds what the type needs
-- (the options of a select, the limits of a number).

CREATE TABLE projects.prj007_field (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	type VARCHAR(20) NOT NULL,
	config jsonb NOT NULL DEFAULT '{}',
	position INTEGER NOT NULL,
	created_at TIMESTAMPTZ NOT NULL
);

ALTER TABLE projects.prj007_field
ADD CONSTRAINT pk_prj007 PRIMARY KEY (id);

ALTER TABLE projects.prj007_field
ADD CONSTRAINT fk_prj007_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj007_field
ADD CONSTRAINT ck_prj007_type CHECK (type IN ('text', 'long-text', 'number', 'decimal', 'date', 'date-time', 'boolean',
	'single-select', 'multi-select', 'url', 'user'));

CREATE UNIQUE INDEX ux_prj007_project_id_name ON projects.prj007_field (project_id, lower(name));
