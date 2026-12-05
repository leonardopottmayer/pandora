-- 20261203120001-create-table-goa001-goal.up.sql

-- A goal: what is measured (kind), how it is judged (shape, rule) and over what time (period or
-- deadline). Kind, shape, rule and period never change after creation (GO-2); the target lives in goa002.

CREATE TABLE goals.goa001_goal (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(80) NOT NULL,
	kind VARCHAR(20) NOT NULL,
	shape VARCHAR(20) NOT NULL,
	rule VARCHAR(20) NOT NULL,
	period VARCHAR(20) NULL,
	unit VARCHAR(20) NULL,
	color CHAR(7) NULL,
	icon VARCHAR(30) NULL,
	weekdays SMALLINT NOT NULL DEFAULT 127,
	pace BOOLEAN NOT NULL DEFAULT true,
	display VARCHAR(20) NOT NULL DEFAULT 'bar',
	starts_on DATE NOT NULL,
	deadline DATE NULL,
	archived_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT pk_goa001 PRIMARY KEY (id);

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_kind CHECK (kind IN ('quantity', 'duration', 'check', 'value', 'scale'));

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_rule CHECK (rule IN ('at-least', 'at-most', 'between', 'reach'));

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_display CHECK (display IN ('ring', 'bar', 'number', 'streak'));

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_weekdays CHECK (weekdays BETWEEN 1 AND 127);

-- GO-1: a recurring goal has a period and no deadline; a deadline goal the reverse, and the rule reach.
ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_shape CHECK (
	(shape = 'recurring' AND period IN ('day', 'week', 'month', 'quarter', 'year') AND deadline IS NULL AND rule <> 'reach')
	OR (shape = 'deadline' AND period IS NULL AND deadline IS NOT NULL AND rule = 'reach'));

CREATE INDEX ix_goa001_user_id ON goals.goa001_goal (user_id);
