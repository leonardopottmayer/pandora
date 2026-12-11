-- 20261212120001-create-table-prj021-capacity.up.sql

-- A member's capacity in a sprint: hours per working day and their own days off.

CREATE TABLE projects.prj021_capacity (
	iteration_id uuid NOT NULL,
	user_id uuid NOT NULL,
	hours_per_day NUMERIC(4, 2) NOT NULL,
	days_off DATE[] NOT NULL DEFAULT '{}'
);

ALTER TABLE projects.prj021_capacity
ADD CONSTRAINT pk_prj021 PRIMARY KEY (iteration_id, user_id);

ALTER TABLE projects.prj021_capacity
ADD CONSTRAINT fk_prj021_iteration FOREIGN KEY (iteration_id) REFERENCES projects.prj010_iteration (id) ON DELETE CASCADE;

ALTER TABLE projects.prj021_capacity
ADD CONSTRAINT ck_prj021_hours_per_day CHECK (hours_per_day BETWEEN 0 AND 24);
