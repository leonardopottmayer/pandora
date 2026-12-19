-- 20270102120003-create-table-car003-position.up.sql

-- A job title held at a company for a period; a promotion is a new position. A null end_date is the current one.

CREATE TABLE career.car003_position (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	company_id uuid NOT NULL,
	title VARCHAR(120) NOT NULL,
	employment_type VARCHAR(20) NOT NULL,
	work_mode VARCHAR(20) NULL,
	start_date DATE NOT NULL,
	end_date DATE NULL,
	summary VARCHAR(2000) NULL,
	notes_page_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car003_position
ADD CONSTRAINT pk_car003 PRIMARY KEY (id);

-- A company with positions is not deleted: the handler refuses it first.
ALTER TABLE career.car003_position
ADD CONSTRAINT fk_car003_company_id FOREIGN KEY (company_id) REFERENCES career.car002_company (id);

ALTER TABLE career.car003_position
ADD CONSTRAINT ck_car003_employment_type CHECK (employment_type IN ('clt', 'pj', 'intern', 'freelance', 'other'));

ALTER TABLE career.car003_position
ADD CONSTRAINT ck_car003_work_mode CHECK (work_mode IN ('onsite', 'hybrid', 'remote'));

ALTER TABLE career.car003_position
ADD CONSTRAINT ck_car003_period CHECK (end_date IS NULL OR end_date >= start_date);

CREATE INDEX ix_car003_user_id ON career.car003_position (user_id);
CREATE INDEX ix_car003_company_id ON career.car003_position (company_id);
