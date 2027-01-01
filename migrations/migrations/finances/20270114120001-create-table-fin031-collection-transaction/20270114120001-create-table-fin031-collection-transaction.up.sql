-- 20270114120001-create-table-fin031-collection-transaction.up.sql
-- Which transactions are in a collection. A transaction can be in several.

CREATE TABLE finances.fin031_collection_transaction (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	collection_id uuid NOT NULL,
	transaction_id uuid NOT NULL,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE finances.fin031_collection_transaction
ADD CONSTRAINT pk_fin031 PRIMARY KEY (id);

ALTER TABLE finances.fin031_collection_transaction
ADD CONSTRAINT uq_fin031_collection_transaction UNIQUE (collection_id, transaction_id);

ALTER TABLE finances.fin031_collection_transaction
ADD CONSTRAINT fk_fin031_collection_id FOREIGN KEY (collection_id)
	REFERENCES finances.fin030_collection (id) ON DELETE CASCADE;

ALTER TABLE finances.fin031_collection_transaction
ADD CONSTRAINT fk_fin031_transaction_id FOREIGN KEY (transaction_id)
	REFERENCES finances.fin008_transaction (id) ON DELETE CASCADE;

CREATE INDEX ix_fin031_transaction_id
ON finances.fin031_collection_transaction (transaction_id);
