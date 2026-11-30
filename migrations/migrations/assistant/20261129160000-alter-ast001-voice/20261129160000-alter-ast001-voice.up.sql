-- 20261129160000-alter-ast001-voice.up.sql
-- Spoken replies. voice_mode says whether the assistant speaks ('off' or 'tts'; live conversation comes
-- later), voice_reply when ('always', or only 'when-spoken' to), and voice_name which of the provider's
-- voices (null = the default voice for the persona's gender). Existing rows stay silent.

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN voice_mode VARCHAR(20) NOT NULL DEFAULT 'off';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN voice_reply VARCHAR(20) NOT NULL DEFAULT 'when-spoken';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN voice_name VARCHAR(40) NULL;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_voice_mode
CHECK (voice_mode IN ('off', 'tts'));

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_voice_reply
CHECK (voice_reply IN ('always', 'when-spoken'));
