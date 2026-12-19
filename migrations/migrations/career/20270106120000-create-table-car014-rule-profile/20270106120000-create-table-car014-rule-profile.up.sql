-- 20270106120000-create-table-car014-rule-profile.up.sql

-- Named writing rules reused by documents: a few checked rules plus free instructions.

CREATE TABLE career.car014_rule_profile (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	name VARCHAR(100) NOT NULL,
	language VARCHAR(10) NOT NULL,
	max_pages SMALLINT NULL,
	min_achievements_per_position SMALLINT NULL,
	max_achievements_per_position SMALLINT NULL,
	achievement_format VARCHAR(10) NOT NULL,
	require_metric BOOLEAN NOT NULL DEFAULT false,
	highlight_technology_ids JSONB NOT NULL DEFAULT '[]',
	instructions VARCHAR(4000) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE career.car014_rule_profile
ADD CONSTRAINT pk_car014 PRIMARY KEY (id);

ALTER TABLE career.car014_rule_profile
ADD CONSTRAINT ck_car014_language CHECK (language IN ('pt-BR', 'en'));

ALTER TABLE career.car014_rule_profile
ADD CONSTRAINT ck_car014_achievement_format CHECK (achievement_format IN ('star', 'xyz', 'any'));

CREATE INDEX ix_car014_user_id ON career.car014_rule_profile (user_id);
