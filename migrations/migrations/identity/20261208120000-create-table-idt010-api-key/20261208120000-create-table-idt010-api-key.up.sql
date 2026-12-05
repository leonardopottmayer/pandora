-- 20261208120000-create-table-idt010-api-key.up.sql

-- A key that calls the API on its owner's behalf: an agent (MCP), an integration, Pandora Desktop.
-- Only the SHA-256 of the key is stored; the key is shown once. A 'listed' key holds at most the
-- permissions in its list, a 'full' key follows its owner's.
CREATE TABLE identity.idt010_api_key (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	kind VARCHAR(20) NOT NULL,
	key_hash VARCHAR(64) NOT NULL,
	key_hint VARCHAR(20) NOT NULL,
	access VARCHAR(10) NOT NULL,
	permissions TEXT[] NOT NULL DEFAULT '{}',
	expires_at TIMESTAMPTZ NULL,
	last_used_at TIMESTAMPTZ NULL,
	revoked_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE identity.idt010_api_key
ADD CONSTRAINT pk_idt010 PRIMARY KEY (id);

ALTER TABLE identity.idt010_api_key
ADD CONSTRAINT uq_idt010_key_hash UNIQUE (key_hash);

ALTER TABLE identity.idt010_api_key
ADD CONSTRAINT fk_idt010_user_id FOREIGN KEY (user_id)
REFERENCES identity.idt001_user (id) ON DELETE CASCADE;

ALTER TABLE identity.idt010_api_key
ADD CONSTRAINT chk_idt010_kind
CHECK (kind IN ('agent', 'integration', 'desktop', 'app'));

ALTER TABLE identity.idt010_api_key
ADD CONSTRAINT chk_idt010_access
CHECK (access IN ('full', 'listed'));

CREATE INDEX ix_idt010_user_id_active ON identity.idt010_api_key (user_id) WHERE revoked_at IS NULL;
