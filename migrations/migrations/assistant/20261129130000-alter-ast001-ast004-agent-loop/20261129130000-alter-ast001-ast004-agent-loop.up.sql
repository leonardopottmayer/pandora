-- 20261129130000-alter-ast001-ast004-agent-loop.up.sql
-- The agent loop. ast001 gets what the user shares with the model, per area: when an area is shared,
-- tool results from it go back to the model so it can add up, compare and chain steps; when not, the
-- model gets a content-free line and the result goes only to the user. Everything starts unshared, which
-- is how the assistant behaved before. ast004 gets the turn and step each call came from, and the
-- model's thinking tokens, billed as output.

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN share_agenda BOOLEAN NOT NULL DEFAULT false;

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN share_finances BOOLEAN NOT NULL DEFAULT false;

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN share_notes BOOLEAN NOT NULL DEFAULT false;

-- Every call of one user message shares a turn_id; step is the loop round (1-based) that made it.
-- Rows written before the loop have neither.
ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN turn_id UUID NULL;

ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN step SMALLINT NULL;

ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN thinking_tokens INTEGER NOT NULL DEFAULT 0;

-- False when the model's own closing reply (a row of the turn with no command) told this result in its
-- words, so the chat shows that reply instead; the history still lists every row.
ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN shown BOOLEAN NOT NULL DEFAULT true;
