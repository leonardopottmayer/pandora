-- 20270102120001-create-table-car001-profile.up.sql

-- The resume header: one row per user, created on the first save.

CREATE TABLE career.car001_profile (
	user_id uuid NOT NULL,
	full_name VARCHAR(120) NULL,
	headline VARCHAR(200) NULL,
	email VARCHAR(200) NULL,
	phone VARCHAR(40) NULL,
	location VARCHAR(120) NULL,
	links JSONB NOT NULL DEFAULT '[]',
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car001_profile
ADD CONSTRAINT pk_car001 PRIMARY KEY (user_id);
