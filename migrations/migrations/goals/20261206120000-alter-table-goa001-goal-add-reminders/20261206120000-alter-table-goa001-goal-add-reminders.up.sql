-- 20261206120000-alter-table-goa001-goal-add-reminders.up.sql

-- G3: reminder times (GO-15, in the user's time zone), shortcuts (GO-18) and the slot of the last reminder
-- sent (GO-17). Up to 6 times and 3 shortcuts; only a manual goal has either.

ALTER TABLE goals.goa001_goal
ADD COLUMN reminder_times TIME[] NOT NULL DEFAULT '{}',
ADD COLUMN quick_values NUMERIC(18,4)[] NOT NULL DEFAULT '{}',
ADD COLUMN last_reminded_at TIMESTAMPTZ NULL;

ALTER TABLE goals.goa001_goal
ADD CONSTRAINT ck_goa001_reminders CHECK (
	cardinality(reminder_times) <= 6 AND cardinality(quick_values) <= 3
	AND (source = 'manual' OR (cardinality(reminder_times) = 0 AND cardinality(quick_values) = 0)));
