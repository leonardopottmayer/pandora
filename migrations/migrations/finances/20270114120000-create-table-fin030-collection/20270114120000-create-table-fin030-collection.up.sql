-- 20270114120000-create-table-fin030-collection.up.sql
-- A box the user puts transactions in (a trip, a renovation), to see what they add up to.

CREATE TABLE finances.fin030_collection (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	color VARCHAR(20) NULL,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE finances.fin030_collection
ADD CONSTRAINT pk_fin030 PRIMARY KEY (id);

ALTER TABLE finances.fin030_collection
ADD CONSTRAINT uq_fin030_user_name UNIQUE (user_id, name);
