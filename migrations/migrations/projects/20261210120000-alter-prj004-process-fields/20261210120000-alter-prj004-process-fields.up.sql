-- 20261210120000-alter-prj004-process-fields.up.sql

-- What a type adds to its form: a template the description starts from, and the system fields it hides.
-- Existing types get no template and hide nothing.

ALTER TABLE projects.prj004_item_type
ADD COLUMN description_template TEXT NULL;

ALTER TABLE projects.prj004_item_type
ADD COLUMN hidden_system_fields TEXT[] NOT NULL DEFAULT '{}';
