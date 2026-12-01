-- 20261130120000-alter-ast001-voice-speed.up.sql
-- How fast spoken replies play by default: 0.5, 1, 1.5 or 2 times, the pitch kept (the web stretches the
-- audio in time). Existing rows play at normal speed.

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN voice_speed NUMERIC(3, 2) NOT NULL DEFAULT 1.00;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_voice_speed
CHECK (voice_speed IN (0.5, 1, 1.5, 2));
