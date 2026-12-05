-- 20261207120000-alter-table-goa001-goal-reminders-limit.down.sql

-- Back to 6 times: fails while a goal has more than 6, which must be trimmed first.

ALTER TABLE goals.goa001_goal
DROP CONSTRAINT ck_goa001_reminders,
ADD CONSTRAINT ck_goa001_reminders CHECK (
	cardinality(reminder_times) <= 6 AND cardinality(quick_values) <= 3
	AND (source = 'manual' OR (cardinality(reminder_times) = 0 AND cardinality(quick_values) = 0)));
