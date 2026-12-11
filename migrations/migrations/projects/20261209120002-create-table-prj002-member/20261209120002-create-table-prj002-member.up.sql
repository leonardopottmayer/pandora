-- 20261209120002-create-table-prj002-member.up.sql

-- Who takes part in a project and with which role. Every access check goes through this table, never
-- through prj001.created_by; for now the creator is the only member, as admin.

CREATE TABLE projects.prj002_member (
	project_id uuid NOT NULL,
	user_id uuid NOT NULL,
	role VARCHAR(10) NOT NULL,
	added_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE projects.prj002_member
ADD CONSTRAINT pk_prj002 PRIMARY KEY (project_id, user_id);

ALTER TABLE projects.prj002_member
ADD CONSTRAINT fk_prj002_project FOREIGN KEY (project_id) REFERENCES projects.prj001_project (id) ON DELETE CASCADE;

ALTER TABLE projects.prj002_member
ADD CONSTRAINT ck_prj002_role CHECK (role IN ('admin', 'member', 'reader'));

CREATE INDEX ix_prj002_user_id ON projects.prj002_member (user_id);
