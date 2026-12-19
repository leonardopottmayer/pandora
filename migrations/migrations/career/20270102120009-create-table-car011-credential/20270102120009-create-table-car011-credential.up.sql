-- 20270102120009-create-table-car011-credential.up.sql

-- Education, certifications, courses, languages and awards.

CREATE TABLE career.car011_credential (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	title VARCHAR(200) NOT NULL,
	institution VARCHAR(200) NULL,
	level VARCHAR(60) NULL,
	start_date DATE NULL,
	end_date DATE NULL,
	url VARCHAR(300) NULL,
	details VARCHAR(2000) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car011_credential
ADD CONSTRAINT pk_car011 PRIMARY KEY (id);

ALTER TABLE career.car011_credential
ADD CONSTRAINT ck_car011_kind CHECK (kind IN ('education', 'certification', 'course', 'language', 'award'));

ALTER TABLE career.car011_credential
ADD CONSTRAINT ck_car011_period CHECK (start_date IS NULL OR end_date IS NULL OR end_date >= start_date);

CREATE INDEX ix_car011_user_id ON career.car011_credential (user_id);
