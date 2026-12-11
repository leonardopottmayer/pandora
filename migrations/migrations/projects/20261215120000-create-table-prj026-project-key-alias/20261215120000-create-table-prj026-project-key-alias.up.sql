-- 20261215120000-create-table-prj026-project-key-alias.up.sql

-- The keys a project had before it was renamed. An old key keeps resolving to the project (its URLs, its items'
-- keys such as PAN-7 in notes and commits) and stays reserved: no other project may take it.

CREATE TABLE projects.prj026_project_key_alias (
	key VARCHAR(10) NOT NULL,
	project_id uuid NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj026_project_key_alias
ADD CONSTRAINT pk_prj026 PRIMARY KEY (key);

ALTER TABLE projects.prj026_project_key_alias
ADD CONSTRAINT fk_prj026_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

CREATE INDEX ix_prj026_project ON projects.prj026_project_key_alias (project_id);
