-- 20261129120000-alter-ast001-add-persona.down.sql
-- Drops the persona columns; the assistant goes back to the fixed name and tone.

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_humor_level;

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_persona_style;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN persona_notes;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN humor_level;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN persona_style;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN assistant_name;
