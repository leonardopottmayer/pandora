-- 20261130120000-alter-ast001-voice-speed.down.sql
-- Drops the spoken-reply speed.

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_voice_speed;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN voice_speed;
