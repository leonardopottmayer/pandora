-- 20261213120100-create-table-prj022-saved-query.up.sql

-- A query a user saved in a project: the query tree (filter, sort, columns, group by, mode) as JSON. A shared one
-- is listed to every member; only its owner changes it.

CREATE TABLE projects.prj022_saved_query (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	owner_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	query jsonb NOT NULL,
	is_shared BOOLEAN NOT NULL DEFAULT false,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
	updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj022_saved_query
ADD CONSTRAINT pk_prj022 PRIMARY KEY (id);

ALTER TABLE projects.prj022_saved_query
ADD CONSTRAINT fk_prj022_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

CREATE UNIQUE INDEX ux_prj022_project_owner_name ON projects.prj022_saved_query (project_id, owner_id, lower(name));
