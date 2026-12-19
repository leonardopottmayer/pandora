-- 20270102120006-create-table-car006-technology.up.sql

-- A technology, practice or tool. Its time is computed from the positions and projects linked to it.

CREATE TABLE career.car006_technology (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(60) NOT NULL,
	category VARCHAR(20) NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car006_technology
ADD CONSTRAINT pk_car006 PRIMARY KEY (id);

ALTER TABLE career.car006_technology
ADD CONSTRAINT ck_car006_category CHECK (category IN ('language', 'framework', 'database', 'cloud', 'tool', 'practice', 'other'));

CREATE UNIQUE INDEX ux_car006_user_name ON career.car006_technology (user_id, lower(name));
