-- 20261129120000-alter-ast001-add-persona.up.sql
-- The assistant's persona: the name the user gives it and how it talks. It shapes only the tone of what
-- the model writes; the rules and confirmations stay the same. Existing rows get the factory persona
-- (Pandora, plain, rare humour), so nothing needs migrating.

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN assistant_name VARCHAR(40) NOT NULL DEFAULT 'Pandora';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN persona_style VARCHAR(20) NOT NULL DEFAULT 'plain';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN humor_level SMALLINT NOT NULL DEFAULT 1;

-- Free text the user writes about the personality ("call me boss"), capped to keep the prompt small.
ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN persona_notes VARCHAR(500) NULL;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_persona_style
CHECK (persona_style IN ('plain', 'witty', 'butler'));

-- 0 none, 1 rare, 2 occasional, 3 frequent.
ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_humor_level
CHECK (humor_level BETWEEN 0 AND 3);
