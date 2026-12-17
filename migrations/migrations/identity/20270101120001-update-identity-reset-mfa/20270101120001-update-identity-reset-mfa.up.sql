-- 20270101120001-update-identity-reset-mfa.up.sql
-- Two-factor moves to the Tars TOTP library, which protects the secret with Tars data protection and hashes
-- recovery codes another way: the old secrets and codes cannot be read by it. Every user's two-factor is
-- turned off and set up again from the account page.

DELETE FROM identity.idt008_mfa_challenge;
DELETE FROM identity.idt007_mfa_recovery_code;
DELETE FROM identity.idt006_mfa_credential;

UPDATE identity.idt001_user
SET mfa_enabled = false
WHERE mfa_enabled;
