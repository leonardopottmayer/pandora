-- 20270102120004-create-table-car004-salary.up.sql

-- Salary history of a position. Private: never read by the AI context builder, hidden by privacy mode.

CREATE TABLE career.car004_salary (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	position_id uuid NOT NULL,
	effective_from DATE NOT NULL,
	amount NUMERIC(14, 2) NOT NULL,
	currency VARCHAR(3) NOT NULL,
	period VARCHAR(20) NOT NULL,
	benefits VARCHAR(1000) NULL,
	note VARCHAR(1000) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car004_salary
ADD CONSTRAINT pk_car004 PRIMARY KEY (id);

ALTER TABLE career.car004_salary
ADD CONSTRAINT fk_car004_position_id FOREIGN KEY (position_id) REFERENCES career.car003_position (id) ON DELETE CASCADE;

ALTER TABLE career.car004_salary
ADD CONSTRAINT ck_car004_amount CHECK (amount >= 0);

ALTER TABLE career.car004_salary
ADD CONSTRAINT ck_car004_period CHECK (period IN ('monthly', 'yearly', 'hourly'));

CREATE INDEX ix_car004_position_id ON career.car004_salary (position_id);
CREATE INDEX ix_car004_user_id ON career.car004_salary (user_id);
