-- 20261129160000-alter-ast001-voice.down.sql
-- Drops the spoken-reply settings.

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_voice_reply;

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_voice_mode;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN voice_name;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN voice_reply;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN voice_mode;
