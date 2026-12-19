-- 20270105120000-create-table-car009-achievement.up.sql

-- One delivery written for an audience: STAR, XYZ or free text, and its finished bullet.

CREATE TABLE career.car009_achievement (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	position_id uuid NULL,
	project_id uuid NULL,
	title VARCHAR(200) NOT NULL,
	format VARCHAR(10) NOT NULL,
	situation VARCHAR(2000) NULL,
	task VARCHAR(2000) NULL,
	action VARCHAR(2000) NULL,
	result VARCHAR(2000) NULL,
	metric VARCHAR(200) NULL,
	text VARCHAR(2000) NOT NULL,
	language VARCHAR(10) NOT NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car009_achievement
ADD CONSTRAINT pk_car009 PRIMARY KEY (id);

-- An achievement outlives the position or project it was about, like a log entry.
ALTER TABLE career.car009_achievement
ADD CONSTRAINT fk_car009_position_id FOREIGN KEY (position_id) REFERENCES career.car003_position (id) ON DELETE SET NULL;

ALTER TABLE career.car009_achievement
ADD CONSTRAINT fk_car009_project_id FOREIGN KEY (project_id) REFERENCES career.car005_project (id) ON DELETE SET NULL;

ALTER TABLE career.car009_achievement
ADD CONSTRAINT ck_car009_format CHECK (format IN ('star', 'xyz', 'free'));

ALTER TABLE career.car009_achievement
ADD CONSTRAINT ck_car009_language CHECK (language IN ('pt-BR', 'en'));

CREATE INDEX ix_car009_user_id ON career.car009_achievement (user_id);
