-- 20261217120010-create-table-wbd010-pack-grant.up.sql

-- A user's access to a pack with access granted. source says where it came from (admin: given by hand; purchase:
-- bought). expires_at NULL never ends; once it passes the user keeps what is already drawn but cannot add more.

CREATE TABLE whiteboards.wbd010_pack_grant (
	pack_id uuid NOT NULL,
	user_id uuid NOT NULL,
	source VARCHAR(20) NOT NULL,
	granted_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	expires_at TIMESTAMPTZ NULL
);

ALTER TABLE whiteboards.wbd010_pack_grant
ADD CONSTRAINT pk_wbd010 PRIMARY KEY (pack_id, user_id);

ALTER TABLE whiteboards.wbd010_pack_grant
ADD CONSTRAINT fk_wbd010_pack FOREIGN KEY (pack_id) REFERENCES whiteboards.wbd008_pack (id) ON DELETE CASCADE;

ALTER TABLE whiteboards.wbd010_pack_grant
ADD CONSTRAINT ck_wbd010_source CHECK (source IN ('admin', 'purchase'));

CREATE INDEX ix_wbd010_user_id ON whiteboards.wbd010_pack_grant (user_id);
