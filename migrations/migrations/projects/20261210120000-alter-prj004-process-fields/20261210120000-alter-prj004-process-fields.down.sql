-- 20261210120000-alter-prj004-process-fields.down.sql

ALTER TABLE projects.prj004_item_type
DROP COLUMN hidden_system_fields;

ALTER TABLE projects.prj004_item_type
DROP COLUMN description_template;
