-- 20261222120000-alter-stu003-add-source-block-ids.up.sql

-- The ids of the page blocks a generated card is based on (E2), as a JSON array of strings.

ALTER TABLE study.stu003_card
ADD COLUMN source_block_ids JSONB NULL;
