-- 20270104120001-create-table-car012-import.up.sql

-- A resume or profile text read by AI into drafts; a job reads the queued ones.

CREATE TABLE career.car012_import (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	source VARCHAR(10) NOT NULL,
	origin VARCHAR(10) NOT NULL,
	library_file_id uuid NULL,
	text TEXT NULL,
	status VARCHAR(10) NOT NULL,
	error VARCHAR(1000) NULL,
	started_at TIMESTAMPTZ NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car012_import
ADD CONSTRAINT pk_car012 PRIMARY KEY (id);

ALTER TABLE career.car012_import
ADD CONSTRAINT ck_car012_source CHECK (
	source = 'file' AND library_file_id IS NOT NULL AND text IS NULL
	OR source = 'text' AND text IS NOT NULL AND library_file_id IS NULL);

ALTER TABLE career.car012_import
ADD CONSTRAINT ck_car012_origin CHECK (origin IN ('app', 'mcp'));

ALTER TABLE career.car012_import
ADD CONSTRAINT ck_car012_status CHECK (status IN ('queued', 'reading', 'read', 'failed'));

CREATE INDEX ix_car012_user_id ON career.car012_import (user_id, created_at DESC);

CREATE INDEX ix_car012_pending ON career.car012_import (created_at) WHERE status IN ('queued', 'reading');
