-- 20270105120002-alter-table-car007-add-achievement.down.sql

DELETE FROM career.car007_technology_link WHERE achievement_id IS NOT NULL;

DROP INDEX career.ux_car007_owner_technology;
CREATE UNIQUE INDEX ux_car007_owner_technology ON career.car007_technology_link
	(COALESCE(position_id, project_id, log_entry_id), technology_id);

ALTER TABLE career.car007_technology_link DROP CONSTRAINT ck_car007_owner;
ALTER TABLE career.car007_technology_link
ADD CONSTRAINT ck_car007_owner CHECK (num_nonnulls(position_id, project_id, log_entry_id) = 1);

ALTER TABLE career.car007_technology_link DROP COLUMN achievement_id;
