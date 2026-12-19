-- 20270106120001-create-table-car015-document.up.sql

-- A saved output (resume, LinkedIn, GitHub): its structured content, template and a copy of the rules it followed.

CREATE TABLE career.car015_document (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	kind VARCHAR(10) NOT NULL,
	title VARCHAR(200) NOT NULL,
	note VARCHAR(2000) NULL,
	target VARCHAR(8000) NULL,
	template_key VARCHAR(30) NULL,
	language VARCHAR(10) NOT NULL,
	rules JSONB NULL,
	rule_profile_id uuid NULL,
	content JSONB NOT NULL,
	origin VARCHAR(10) NOT NULL,
	copied_from_id uuid NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car015_document
ADD CONSTRAINT pk_car015 PRIMARY KEY (id);

-- The document keeps its copy of the rules; the profile and the original may go.
ALTER TABLE career.car015_document
ADD CONSTRAINT fk_car015_rule_profile_id FOREIGN KEY (rule_profile_id) REFERENCES career.car014_rule_profile (id) ON DELETE SET NULL;

ALTER TABLE career.car015_document
ADD CONSTRAINT fk_car015_copied_from_id FOREIGN KEY (copied_from_id) REFERENCES career.car015_document (id) ON DELETE SET NULL;

ALTER TABLE career.car015_document
ADD CONSTRAINT ck_car015_kind CHECK (kind IN ('resume', 'linkedin', 'github'));

ALTER TABLE career.car015_document
ADD CONSTRAINT ck_car015_language CHECK (language IN ('pt-BR', 'en'));

ALTER TABLE career.car015_document
ADD CONSTRAINT ck_car015_origin CHECK (origin IN ('manual', 'ai'));

CREATE INDEX ix_car015_user_id ON career.car015_document (user_id);
