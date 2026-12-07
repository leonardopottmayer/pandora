-- 20261214120000-create-table-prj025-dashboard.up.sql

-- A dashboard of a project: a grid of widgets (reports, query charts, counts, lists) kept as one JSON array, since
-- a widget has no life outside its dashboard. A shared one is listed to every member; only its owner changes it.

CREATE TABLE projects.prj025_dashboard (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	owner_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	is_shared BOOLEAN NOT NULL DEFAULT false,
	widgets jsonb NOT NULL DEFAULT '[]',
	created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
	updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj025_dashboard
ADD CONSTRAINT pk_prj025 PRIMARY KEY (id);

ALTER TABLE projects.prj025_dashboard
ADD CONSTRAINT fk_prj025_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

CREATE UNIQUE INDEX ux_prj025_project_owner_name ON projects.prj025_dashboard (project_id, owner_id, lower(name));
