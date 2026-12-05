-- 20261203120002-create-table-goa002-goal-target.up.sql

-- The target of a goal from a date on (GO-4): a period is judged by the row valid on its first day, so
-- changing the target never changes the past.

CREATE TABLE goals.goa002_goal_target (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	goal_id uuid NOT NULL,
	starts_on DATE NOT NULL,
	target NUMERIC(18, 4) NOT NULL,
	target_max NUMERIC(18, 4) NULL
);

ALTER TABLE goals.goa002_goal_target
ADD CONSTRAINT pk_goa002 PRIMARY KEY (id);

ALTER TABLE goals.goa002_goal_target
ADD CONSTRAINT fk_goa002_goal_id FOREIGN KEY (goal_id) REFERENCES goals.goa001_goal (id) ON DELETE CASCADE;

ALTER TABLE goals.goa002_goal_target
ADD CONSTRAINT uq_goa002_goal_starts_on UNIQUE (goal_id, starts_on);

ALTER TABLE goals.goa002_goal_target
ADD CONSTRAINT ck_goa002_target CHECK (target > 0 AND (target_max IS NULL OR target_max > target));
