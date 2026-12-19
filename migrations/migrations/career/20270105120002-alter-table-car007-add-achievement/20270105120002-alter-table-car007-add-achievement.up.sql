-- 20270105120002-alter-table-car007-add-achievement.up.sql

-- Achievements carry technologies too; like log entries, they add no time.

ALTER TABLE career.car007_technology_link ADD COLUMN achievement_id uuid NULL;

ALTER TABLE career.car007_technology_link
ADD CONSTRAINT fk_car007_achievement_id FOREIGN KEY (achievement_id) REFERENCES career.car009_achievement (id) ON DELETE CASCADE;

ALTER TABLE career.car007_technology_link DROP CONSTRAINT ck_car007_owner;
ALTER TABLE career.car007_technology_link
ADD CONSTRAINT ck_car007_owner CHECK (num_nonnulls(position_id, project_id, log_entry_id, achievement_id) = 1);

DROP INDEX career.ux_car007_owner_technology;
CREATE UNIQUE INDEX ux_car007_owner_technology ON career.car007_technology_link
	(COALESCE(position_id, project_id, log_entry_id, achievement_id), technology_id);
