-- 20261129130000-alter-ast001-ast004-agent-loop.down.sql
-- Drops the sharing switches and the turn columns; the assistant goes back to one call per message.

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN shown;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN thinking_tokens;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN step;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN turn_id;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN share_notes;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN share_finances;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN share_agenda;
