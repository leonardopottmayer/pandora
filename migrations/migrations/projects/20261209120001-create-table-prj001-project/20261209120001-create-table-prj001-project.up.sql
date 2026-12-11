-- 20261209120001-create-table-prj001-project.up.sql

-- A project. Its key prefixes the item keys (PAN-123); item numbers come from item_sequence, taken with
-- UPDATE ... RETURNING so two creates never get the same number, and are never reused.

CREATE TABLE projects.prj001_project (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	key VARCHAR(10) NOT NULL,
	name VARCHAR(120) NOT NULL,
	description TEXT NULL,
	template VARCHAR(20) NOT NULL,
	item_sequence INTEGER NOT NULL DEFAULT 0,
	created_by uuid NOT NULL,
	archived_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE projects.prj001_project
ADD CONSTRAINT pk_prj001 PRIMARY KEY (id);

ALTER TABLE projects.prj001_project
ADD CONSTRAINT uq_prj001_key UNIQUE (key);

ALTER TABLE projects.prj001_project
ADD CONSTRAINT ck_prj001_key CHECK (key ~ '^[A-Z][A-Z0-9]{1,9}$');

ALTER TABLE projects.prj001_project
ADD CONSTRAINT ck_prj001_template CHECK (template IN ('basic', 'agile', 'scrum'));
