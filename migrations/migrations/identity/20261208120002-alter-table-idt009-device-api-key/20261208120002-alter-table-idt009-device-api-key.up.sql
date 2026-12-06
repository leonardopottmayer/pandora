-- 20261208120002-alter-table-idt009-device-api-key.up.sql

-- Devices become one kind of API key: each device points to a 'desktop' key in idt010, which now
-- holds the secret, the last use and the revocation. Existing keys move with the same hash, so a
-- paired computer keeps working. The old columns stay, unused, for one release (rollback).
ALTER TABLE identity.idt009_device
ADD COLUMN api_key_id uuid NULL;

ALTER TABLE identity.idt009_device
ADD CONSTRAINT fk_idt009_api_key_id FOREIGN KEY (api_key_id)
REFERENCES identity.idt010_api_key (id) ON DELETE CASCADE;

CREATE UNIQUE INDEX uq_idt009_api_key_id ON identity.idt009_device (api_key_id);

ALTER TABLE identity.idt009_device
ALTER COLUMN key_hash DROP NOT NULL;

-- What the Files agent needs: read its roots and run scans.
INSERT INTO identity.idt010_api_key
	(user_id, name, kind, key_hash, key_hint, access, permissions, last_used_at, revoked_at, created_at, updated_at)
SELECT user_id, name, 'desktop', key_hash, 'pdk_…', 'listed', '{files.roots.read,files.scans.run}',
	last_seen_at, revoked_at, created_at, created_at
FROM identity.idt009_device;

UPDATE identity.idt009_device d
SET api_key_id = k.id
FROM identity.idt010_api_key k
WHERE k.key_hash = d.key_hash;
