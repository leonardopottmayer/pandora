-- 20261209120006-create-table-prj012-item.up.sql

-- A work item. Rich text fields hold a Notes block document ({ version, blocks }). version is the
-- optimistic concurrency number: a stale update gets 409.

CREATE TABLE projects.prj012_item (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	project_id uuid NOT NULL,
	number INTEGER NOT NULL,
	item_type_id uuid NOT NULL,
	parent_id uuid NULL,
	title VARCHAR(255) NOT NULL,
	description JSONB NULL,
	acceptance_criteria JSONB NULL,
	state_id uuid NOT NULL,
	priority SMALLINT NULL,
	assignee_id uuid NULL,
	reporter_id uuid NULL,
	story_points NUMERIC(8, 2) NULL,
	original_work NUMERIC(8, 2) NULL,
	remaining_work NUMERIC(8, 2) NULL,
	completed_work NUMERIC(8, 2) NULL,
	start_date DATE NULL,
	due_date DATE NULL,
	target_date DATE NULL,
	tags TEXT[] NOT NULL DEFAULT '{}',
	version INTEGER NOT NULL DEFAULT 1,
	created_by uuid NOT NULL,
	state_changed_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	closed_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT pk_prj012 PRIMARY KEY (id);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT uq_prj012_project_number UNIQUE (project_id, number);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_item_type FOREIGN KEY (item_type_id) REFERENCES projects.prj004_item_type (id);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_state FOREIGN KEY (state_id) REFERENCES projects.prj005_state (id);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT fk_prj012_parent FOREIGN KEY (parent_id) REFERENCES projects.prj012_item (id);

ALTER TABLE projects.prj012_item
ADD CONSTRAINT ck_prj012_priority CHECK (priority BETWEEN 1 AND 4);

CREATE INDEX ix_prj012_parent_id ON projects.prj012_item (parent_id);
