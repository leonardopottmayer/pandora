-- 20270102120002-create-table-car002-company.up.sql

-- A company the user worked at. Long text lives in an optional Notes page (Career keeps only its id).

CREATE TABLE career.car002_company (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(120) NOT NULL,
	website VARCHAR(300) NULL,
	location VARCHAR(120) NULL,
	notes_page_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car002_company
ADD CONSTRAINT pk_car002 PRIMARY KEY (id);

CREATE INDEX ix_car002_user_id ON career.car002_company (user_id);
