-- 20261203120003-create-table-goa003-entry.up.sql

-- One logged value of a goal on a day (any day up to the user's today). A check goal takes one per day,
-- enforced by the handler.

CREATE TABLE goals.goa003_entry (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	goal_id uuid NOT NULL,
	user_id uuid NOT NULL,
	occurred_on DATE NOT NULL,
	occurred_at TIME NULL,
	value NUMERIC(18, 4) NOT NULL,
	note VARCHAR(200) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE goals.goa003_entry
ADD CONSTRAINT pk_goa003 PRIMARY KEY (id);

ALTER TABLE goals.goa003_entry
ADD CONSTRAINT fk_goa003_goal_id FOREIGN KEY (goal_id) REFERENCES goals.goa001_goal (id) ON DELETE CASCADE;

ALTER TABLE goals.goa003_entry
ADD CONSTRAINT ck_goa003_value CHECK (value > 0);

CREATE INDEX ix_goa003_user_occurred_on ON goals.goa003_entry (user_id, occurred_on);
