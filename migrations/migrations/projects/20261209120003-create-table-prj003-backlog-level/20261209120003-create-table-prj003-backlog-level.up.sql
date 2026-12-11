-- 20261209120003-create-table-prj003-backlog-level.up.sql

-- A level of a project's hierarchy: portfolio levels (any number), one requirement level, one task level.

CREATE TABLE projects.prj003_backlog_level (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	kind VARCHAR(20) NOT NULL,
	position INTEGER NOT NULL
);

ALTER TABLE projects.prj003_backlog_level
ADD CONSTRAINT pk_prj003 PRIMARY KEY (id);

ALTER TABLE projects.prj003_backlog_level
ADD CONSTRAINT fk_prj003_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj003_backlog_level
ADD CONSTRAINT ck_prj003_kind CHECK (kind IN ('portfolio', 'requirement', 'task'));

CREATE INDEX ix_prj003_project_id ON projects.prj003_backlog_level (project_id);
