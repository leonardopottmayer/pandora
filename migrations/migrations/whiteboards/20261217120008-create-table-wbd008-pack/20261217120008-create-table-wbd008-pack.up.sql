-- 20261217120008-create-table-wbd008-pack.up.sql

-- A pack of icons, shapes and templates. A system pack (owner_user_id NULL) ships in the code with a fixed id and is
-- synced here at startup when its revision changes; a user pack was uploaded through the web and only its owner sees
-- it. Boards name pack content by key (lucide:monitor), so the key is what the backend looks a pack up by.
-- access free: every user sees it; granted: only users with a grant (wbd010). A retired pack accepts no new items on
-- boards, but what is already drawn keeps showing, as it does when a grant ends.

CREATE TABLE whiteboards.wbd008_pack (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	key VARCHAR(50) NOT NULL,
	owner_user_id uuid NULL,
	name VARCHAR(100) NOT NULL,
	description VARCHAR(500) NULL,
	access VARCHAR(20) NOT NULL DEFAULT 'free',
	revision INT NOT NULL DEFAULT 1,
	status VARCHAR(20) NOT NULL DEFAULT 'active',
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE whiteboards.wbd008_pack
ADD CONSTRAINT pk_wbd008 PRIMARY KEY (id);

ALTER TABLE whiteboards.wbd008_pack
ADD CONSTRAINT ck_wbd008_key CHECK (key ~ '^[a-z0-9]+(-[a-z0-9]+)*$');

ALTER TABLE whiteboards.wbd008_pack
ADD CONSTRAINT ck_wbd008_access CHECK (access IN ('free', 'granted'));

ALTER TABLE whiteboards.wbd008_pack
ADD CONSTRAINT ck_wbd008_status CHECK (status IN ('active', 'retired'));

ALTER TABLE whiteboards.wbd008_pack
ADD CONSTRAINT ck_wbd008_revision CHECK (revision >= 1);

-- System keys are unique; a user's keys are unique among their packs. A user pack may not take a system key: the
-- backend checks that, across the two indexes.
CREATE UNIQUE INDEX uq_wbd008_system_key ON whiteboards.wbd008_pack (key) WHERE owner_user_id IS NULL;

CREATE UNIQUE INDEX uq_wbd008_owner_key ON whiteboards.wbd008_pack (owner_user_id, key) WHERE owner_user_id IS NOT NULL;
