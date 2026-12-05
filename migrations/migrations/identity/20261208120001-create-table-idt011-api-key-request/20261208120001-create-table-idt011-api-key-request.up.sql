-- 20261208120001-create-table-idt011-api-key-request.up.sql

-- One row per request made with an API key: what the key did. Kept forever.
CREATE TABLE identity.idt011_api_key_request (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	api_key_id uuid NOT NULL,
	user_id uuid NOT NULL,
	method VARCHAR(10) NOT NULL,
	operation VARCHAR(200) NOT NULL,
	status SMALLINT NOT NULL,
	duration_ms INTEGER NOT NULL,
	ip VARCHAR(45) NULL,
	user_agent VARCHAR(300) NULL,
	occurred_at TIMESTAMPTZ NOT NULL
);

ALTER TABLE identity.idt011_api_key_request
ADD CONSTRAINT pk_idt011 PRIMARY KEY (id);

ALTER TABLE identity.idt011_api_key_request
ADD CONSTRAINT fk_idt011_api_key_id FOREIGN KEY (api_key_id)
REFERENCES identity.idt010_api_key (id) ON DELETE CASCADE;

CREATE INDEX ix_idt011_api_key_id_occurred_at ON identity.idt011_api_key_request (api_key_id, occurred_at DESC);
