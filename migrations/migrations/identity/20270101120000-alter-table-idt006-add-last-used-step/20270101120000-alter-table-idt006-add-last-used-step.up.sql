-- 20270101120000-alter-table-idt006-add-last-used-step.up.sql
-- The last 30-second step a TOTP code was accepted for: a code is never accepted twice (Tars TOTP, no replay).

ALTER TABLE identity.idt006_mfa_credential
ADD COLUMN last_used_step BIGINT NULL;
