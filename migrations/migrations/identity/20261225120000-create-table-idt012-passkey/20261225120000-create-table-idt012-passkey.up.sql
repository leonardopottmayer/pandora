-- 20261225120000-create-table-idt012-passkey.up.sql

-- A user's passkeys (WebAuthn credentials): the public key, the signature counter and the user's label.
CREATE TABLE identity.idt012_passkey (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	credential_id BYTEA NOT NULL,
	public_key BYTEA NOT NULL,
	sign_count BIGINT NOT NULL,
	aaguid uuid NULL,
	transports VARCHAR(100) NULL,
	backup_eligible BOOLEAN NOT NULL,
	backed_up BOOLEAN NOT NULL,
	name VARCHAR(100) NOT NULL,
	created_at TIMESTAMPTZ NOT NULL,
	last_used_at TIMESTAMPTZ NULL
);

ALTER TABLE identity.idt012_passkey
ADD CONSTRAINT pk_idt012 PRIMARY KEY (id);

ALTER TABLE identity.idt012_passkey
ADD CONSTRAINT fk_idt012_user_id FOREIGN KEY (user_id)
REFERENCES identity.idt001_user (id) ON DELETE CASCADE;

ALTER TABLE identity.idt012_passkey
ADD CONSTRAINT uq_idt012_credential_id UNIQUE (credential_id);

CREATE INDEX ix_idt012_user_id ON identity.idt012_passkey (user_id);
