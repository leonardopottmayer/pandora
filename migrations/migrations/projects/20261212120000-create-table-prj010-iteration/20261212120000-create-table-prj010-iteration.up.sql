-- 20261212120000-create-table-prj010-iteration.up.sql

-- A project's iterations as a tree (2026 › Q4 › Sprint 23). An iteration with both dates is a sprint; days_off are
-- the team's days off inside it. A closed sprint stays closed.

CREATE TABLE projects.prj010_iteration (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	parent_id uuid NULL,
	name VARCHAR(60) NOT NULL,
	start_date DATE NULL,
	end_date DATE NULL,
	goal TEXT NULL,
	state VARCHAR(20) NOT NULL DEFAULT 'planned',
	days_off DATE[] NOT NULL DEFAULT '{}',
	position INTEGER NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT pk_prj010 PRIMARY KEY (id);

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT fk_prj010_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT fk_prj010_parent FOREIGN KEY (parent_id) REFERENCES projects.prj010_iteration (id) ON DELETE CASCADE;

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT ck_prj010_dates CHECK (
	(start_date IS NULL AND end_date IS NULL) OR (start_date IS NOT NULL AND end_date IS NOT NULL AND end_date >= start_date));

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT ck_prj010_goal CHECK (goal IS NULL OR char_length(goal) <= 500);

ALTER TABLE projects.prj010_iteration
ADD CONSTRAINT ck_prj010_state CHECK (state IN ('planned', 'active', 'closed'));

CREATE INDEX ix_prj010_project_id ON projects.prj010_iteration (project_id);
