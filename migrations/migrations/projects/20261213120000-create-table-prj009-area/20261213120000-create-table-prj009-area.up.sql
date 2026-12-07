-- 20261213120000-create-table-prj009-area.up.sql

-- A project's areas as a tree (Backend › Identity). Sibling names are unique ignoring case (checked by the app).

CREATE TABLE projects.prj009_area (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	parent_id uuid NULL,
	name VARCHAR(60) NOT NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj009_area
ADD CONSTRAINT pk_prj009 PRIMARY KEY (id);

ALTER TABLE projects.prj009_area
ADD CONSTRAINT fk_prj009_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj009_area
ADD CONSTRAINT fk_prj009_parent FOREIGN KEY (parent_id) REFERENCES projects.prj009_area (id) ON DELETE CASCADE;

CREATE INDEX ix_prj009_project_id ON projects.prj009_area (project_id);
