-- 20261129140000-alter-ast001-ast004-budget.down.sql
-- Drops the monthly budget and the record of what was sent.

DROP INDEX assistant.ix_ast004_user_created_tokens;

ALTER TABLE assistant.ast004_command_invocation
DROP CONSTRAINT chk_ast004_sent_domain;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN sent_items;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN sent_domain;

ALTER TABLE assistant.ast004_command_invocation
DROP COLUMN cached_prompt_tokens;

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_monthly_token_budget;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN budget_override_month;

ALTER TABLE assistant.ast001_assistant_profile
DROP COLUMN monthly_token_budget;
