-- 20261129150000-alter-ast001-persona-2.down.sql
-- Drops persona 2. Fails while a profile uses the sarcastic or buddy style: move those to another style
-- first, since the old constraint cannot hold them.

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_persona_style;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_persona_style
CHECK (persona_style IN ('plain', 'witty', 'butler'));

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_persona_age;

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_speech_register;

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_persona_gender;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN explain_slang;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN slang_notes;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN persona_age;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN speech_register;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN persona_gender;
