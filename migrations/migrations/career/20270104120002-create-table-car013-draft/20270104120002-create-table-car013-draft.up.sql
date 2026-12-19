-- 20270104120002-create-table-car013-draft.up.sql

-- Something proposed by AI (an import or the Assistant) waiting in the inbox for the user.

CREATE TABLE career.car013_draft (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	kind VARCHAR(20) NOT NULL,
	payload JSONB NOT NULL,
	ref VARCHAR(40) NULL,
	import_id uuid NULL,
	origin VARCHAR(10) NOT NULL,
	match_id uuid NULL,
	status VARCHAR(10) NOT NULL,
	result_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car013_draft
ADD CONSTRAINT pk_car013 PRIMARY KEY (id);

ALTER TABLE career.car013_draft
ADD CONSTRAINT fk_car013_import FOREIGN KEY (import_id) REFERENCES career.car012_import (id) ON DELETE CASCADE;

ALTER TABLE career.car013_draft
ADD CONSTRAINT ck_car013_kind CHECK (kind IN ('company', 'position', 'project', 'credential', 'log-entry'));

ALTER TABLE career.car013_draft
ADD CONSTRAINT ck_car013_origin CHECK (
	origin = 'import' AND import_id IS NOT NULL
	OR origin = 'assistant' AND import_id IS NULL);

ALTER TABLE career.car013_draft
ADD CONSTRAINT ck_car013_status CHECK (status IN ('pending', 'approved', 'rejected', 'merged'));

CREATE INDEX ix_car013_user_id ON career.car013_draft (user_id, status);

CREATE INDEX ix_car013_import_id ON career.car013_draft (import_id);
