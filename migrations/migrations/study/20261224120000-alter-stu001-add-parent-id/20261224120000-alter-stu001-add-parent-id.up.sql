-- 20261224120000-alter-stu001-add-parent-id.up.sql

-- Topics form a tree. Deleting a topic makes its children top-level topics; they keep their cards.

ALTER TABLE study.stu001_topic
ADD COLUMN parent_id uuid NULL;

ALTER TABLE study.stu001_topic
ADD CONSTRAINT fk_stu001_parent_id FOREIGN KEY (parent_id) REFERENCES study.stu001_topic (id) ON DELETE SET NULL;

CREATE INDEX ix_stu001_parent_id ON study.stu001_topic (parent_id);
