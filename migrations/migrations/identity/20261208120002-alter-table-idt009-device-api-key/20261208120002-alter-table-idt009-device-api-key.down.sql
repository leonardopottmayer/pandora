-- 20261208120002-alter-table-idt009-device-api-key.down.sql

-- Devices paired after the move have no key_hash here (it lives in idt010): copy it back before
-- restoring NOT NULL, so the previous image finds every key.
UPDATE identity.idt009_device d
SET key_hash = k.key_hash, last_seen_at = k.last_used_at, revoked_at = k.revoked_at
FROM identity.idt010_api_key k
WHERE k.id = d.api_key_id;

ALTER TABLE identity.idt009_device
ALTER COLUMN key_hash SET NOT NULL;

-- The column goes first: its FK cascades, and deleting the keys would take the devices with them.
DROP INDEX identity.uq_idt009_api_key_id;

ALTER TABLE identity.idt009_device
DROP COLUMN api_key_id;

DELETE FROM identity.idt010_api_key WHERE kind = 'desktop';
