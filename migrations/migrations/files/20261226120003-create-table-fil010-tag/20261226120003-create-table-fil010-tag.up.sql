-- 20261226120003-create-table-fil010-tag.up.sql

-- The user's tags in Files. Library files use them now (fil011); catalog entries will get their own
-- link table against this one.
CREATE TABLE files.fil010_tag (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(50) NOT NULL,
	color VARCHAR(20) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp
);

ALTER TABLE files.fil010_tag
ADD CONSTRAINT pk_fil010 PRIMARY KEY (id);

CREATE UNIQUE INDEX uq_fil010_user_name ON files.fil010_tag (user_id, lower(name));
