-- 20270102120007-create-table-car008-log-entry.up.sql

-- A short note of the day: a decision, a delivery, a learning, a problem.

CREATE TABLE career.car008_log_entry (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	occurred_on DATE NOT NULL,
	kind VARCHAR(20) NOT NULL,
	text VARCHAR(4000) NOT NULL,
	position_id uuid NULL,
	project_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car008_log_entry
ADD CONSTRAINT pk_car008 PRIMARY KEY (id);

-- An entry outlives the position or project it was about.
ALTER TABLE career.car008_log_entry
ADD CONSTRAINT fk_car008_position_id FOREIGN KEY (position_id) REFERENCES career.car003_position (id) ON DELETE SET NULL;

ALTER TABLE career.car008_log_entry
ADD CONSTRAINT fk_car008_project_id FOREIGN KEY (project_id) REFERENCES career.car005_project (id) ON DELETE SET NULL;

ALTER TABLE career.car008_log_entry
ADD CONSTRAINT ck_car008_kind CHECK (kind IN ('decision', 'delivery', 'learning', 'problem', 'note'));

CREATE INDEX ix_car008_user_occurred_on ON career.car008_log_entry (user_id, occurred_on);
