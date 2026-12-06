-- 20261207120000-alter-table-goa001-goal-reminders-limit.up.sql

-- GO-15: a manual goal takes up to 24 reminder times (was 6). Shortcuts stay at 3.

ALTER TABLE goals.goa001_goal
DROP CONSTRAINT ck_goa001_reminders,
ADD CONSTRAINT ck_goa001_reminders CHECK (
	cardinality(reminder_times) <= 24 AND cardinality(quick_values) <= 3
	AND (source = 'manual' OR (cardinality(reminder_times) = 0 AND cardinality(quick_values) = 0)));
