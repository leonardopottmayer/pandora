-- 20261213120001-create-table-prj011-release.up.sql

-- A project's releases: a name unique in the project ignoring case, an optional target date and a state.

CREATE TABLE projects.prj011_release (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	target_date DATE NULL,
	state VARCHAR(20) NOT NULL DEFAULT 'planned',
	description TEXT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj011_release
ADD CONSTRAINT pk_prj011 PRIMARY KEY (id);

ALTER TABLE projects.prj011_release
ADD CONSTRAINT fk_prj011_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj011_release
ADD CONSTRAINT ck_prj011_state CHECK (state IN ('planned', 'released', 'archived'));

ALTER TABLE projects.prj011_release
ADD CONSTRAINT ck_prj011_description CHECK (description IS NULL OR char_length(description) <= 2000);

CREATE UNIQUE INDEX ux_prj011_project_name ON projects.prj011_release (project_id, lower(name));
