-- 20270105120001-create-table-car010-achievement-source.up.sql

-- The log entries an achievement was written from.

CREATE TABLE career.car010_achievement_source (
	achievement_id uuid NOT NULL,
	log_entry_id uuid NOT NULL
);

ALTER TABLE career.car010_achievement_source
ADD CONSTRAINT pk_car010 PRIMARY KEY (achievement_id, log_entry_id);

ALTER TABLE career.car010_achievement_source
ADD CONSTRAINT fk_car010_achievement_id FOREIGN KEY (achievement_id) REFERENCES career.car009_achievement (id) ON DELETE CASCADE;

ALTER TABLE career.car010_achievement_source
ADD CONSTRAINT fk_car010_log_entry_id FOREIGN KEY (log_entry_id) REFERENCES career.car008_log_entry (id) ON DELETE CASCADE;

CREATE INDEX ix_car010_log_entry_id ON career.car010_achievement_source (log_entry_id);
