-- 20261206120000-alter-table-goa001-goal-add-reminders.down.sql

ALTER TABLE goals.goa001_goal
DROP CONSTRAINT ck_goa001_reminders,
DROP COLUMN last_reminded_at,
DROP COLUMN quick_values,
DROP COLUMN reminder_times;
