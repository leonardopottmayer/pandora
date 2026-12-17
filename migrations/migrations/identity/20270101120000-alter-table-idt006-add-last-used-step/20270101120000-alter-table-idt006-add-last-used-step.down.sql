-- 20270101120000-alter-table-idt006-add-last-used-step.down.sql

ALTER TABLE identity.idt006_mfa_credential
DROP COLUMN last_used_step;
