-- 20270102120008-create-table-car007-technology-link.up.sql

-- Where a technology was used: exactly one position, project or log entry. Achievements join in C3.

CREATE TABLE career.car007_technology_link (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	technology_id uuid NOT NULL,
	position_id uuid NULL,
	project_id uuid NULL,
	log_entry_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT pk_car007 PRIMARY KEY (id);

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT fk_car007_technology_id FOREIGN KEY (technology_id) REFERENCES career.car006_technology (id) ON DELETE CASCADE;

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT fk_car007_position_id FOREIGN KEY (position_id) REFERENCES career.car003_position (id) ON DELETE CASCADE;

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT fk_car007_project_id FOREIGN KEY (project_id) REFERENCES career.car005_project (id) ON DELETE CASCADE;

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT fk_car007_log_entry_id FOREIGN KEY (log_entry_id) REFERENCES career.car008_log_entry (id) ON DELETE CASCADE;

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT ck_car007_owner CHECK (num_nonnulls(position_id, project_id, log_entry_id) = 1);

CREATE UNIQUE INDEX ux_car007_owner_technology ON career.car007_technology_link
	(COALESCE(position_id, project_id, log_entry_id), technology_id);
CREATE INDEX ix_car007_technology_id ON career.car007_technology_link (technology_id);
