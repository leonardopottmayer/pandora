-- 20261210120001-create-table-prj006-transition.up.sql

-- An allowed move between two states of the same type, with the reasons it may carry. A type with no
-- transitions lets an item go from any state to any state.

CREATE TABLE projects.prj006_transition (
	item_type_id uuid NOT NULL,
	from_state_id uuid NOT NULL,
	to_state_id uuid NOT NULL,
	reasons TEXT[] NOT NULL DEFAULT '{}'
);

ALTER TABLE projects.prj006_transition
ADD CONSTRAINT pk_prj006 PRIMARY KEY (from_state_id, to_state_id);

ALTER TABLE projects.prj006_transition
ADD CONSTRAINT fk_prj006_item_type FOREIGN KEY (item_type_id) REFERENCES projects.prj004_item_type (id) ON DELETE CASCADE;

ALTER TABLE projects.prj006_transition
ADD CONSTRAINT fk_prj006_from_state FOREIGN KEY (from_state_id) REFERENCES projects.prj005_state (id) ON DELETE CASCADE;

ALTER TABLE projects.prj006_transition
ADD CONSTRAINT fk_prj006_to_state FOREIGN KEY (to_state_id) REFERENCES projects.prj005_state (id) ON DELETE CASCADE;

ALTER TABLE projects.prj006_transition
ADD CONSTRAINT ck_prj006_states CHECK (from_state_id <> to_state_id);

CREATE INDEX ix_prj006_item_type_id ON projects.prj006_transition (item_type_id);
