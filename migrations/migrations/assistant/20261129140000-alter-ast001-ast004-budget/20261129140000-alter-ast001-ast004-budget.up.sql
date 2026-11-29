-- 20261129140000-alter-ast001-ast004-budget.up.sql
-- The monthly token budget. ast001 gets the limit (null = none) and the month in which the user agreed to
-- go over it ('2026-11'). ast004 gets the cached part of the prompt tokens, and what each call sent to the
-- provider: the area whose result went back to the model and how many items it carried (null when the
-- model got only a content-free line).

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN monthly_token_budget INTEGER NULL;

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN budget_override_month VARCHAR(7) NULL;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_monthly_token_budget
CHECK (monthly_token_budget IS NULL OR monthly_token_budget > 0);

ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN cached_prompt_tokens INTEGER NOT NULL DEFAULT 0;

ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN sent_domain VARCHAR(20) NULL;

ALTER TABLE assistant.ast004_command_invocation
ADD COLUMN sent_items SMALLINT NULL;

ALTER TABLE assistant.ast004_command_invocation
ADD CONSTRAINT chk_ast004_sent_domain
CHECK (sent_domain IS NULL OR sent_domain IN ('agenda', 'finances', 'notes'));

-- The month's usage is summed per user from the first day of the month.
CREATE INDEX ix_ast004_user_created_tokens
ON assistant.ast004_command_invocation (user_id, created_at)
INCLUDE (prompt_tokens, cached_prompt_tokens, completion_tokens, thinking_tokens);
