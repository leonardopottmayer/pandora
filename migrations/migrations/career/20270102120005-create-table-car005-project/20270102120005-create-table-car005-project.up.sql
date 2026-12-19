-- 20270102120005-create-table-car005-project.up.sql

-- A piece of work inside a position, or a personal one (position_id null).

CREATE TABLE career.car005_project (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	position_id uuid NULL,
	name VARCHAR(120) NOT NULL,
	context VARCHAR(2000) NULL,
	role VARCHAR(120) NULL,
	summary VARCHAR(2000) NULL,
	impact VARCHAR(2000) NULL,
	start_date DATE NULL,
	end_date DATE NULL,
	url VARCHAR(300) NULL,
	repository_url VARCHAR(300) NULL,
	notes_page_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car005_project
ADD CONSTRAINT pk_car005 PRIMARY KEY (id);

-- A position with projects is not deleted: the handler refuses it first.
ALTER TABLE career.car005_project
ADD CONSTRAINT fk_car005_position_id FOREIGN KEY (position_id) REFERENCES career.car003_position (id);

ALTER TABLE career.car005_project
ADD CONSTRAINT ck_car005_period CHECK (start_date IS NULL OR end_date IS NULL OR end_date >= start_date);

CREATE INDEX ix_car005_user_id ON career.car005_project (user_id);
CREATE INDEX ix_car005_position_id ON career.car005_project (position_id);
