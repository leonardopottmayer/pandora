-- 20261229120000-create-table-fil013-upload-link.up.sql

-- One-time, short-lived links to send one file to the library over plain HTTP (files_create_upload_link),
-- so an agent's file never passes through the model. Only the SHA-256 of the token is kept.
CREATE TABLE files.fil013_upload_link (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	folder_id uuid NULL,
	token_hash VARCHAR(64) NOT NULL,
	expires_at TIMESTAMPTZ NOT NULL,
	used_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE files.fil013_upload_link
ADD CONSTRAINT pk_fil013 PRIMARY KEY (id);

CREATE UNIQUE INDEX uq_fil013_token_hash ON files.fil013_upload_link (token_hash);
