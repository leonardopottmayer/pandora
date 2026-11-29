-- 20261129150000-alter-ast001-persona-2.up.sql
-- Persona 2: the assistant's gender (how it speaks of itself, and later its voice), two new styles
-- (sarcastic, buddy), how formally it talks, its age (which drives its slang), and a glossary of slang
-- the user teaches it. Existing rows get a feminine, standard-register persona with no age or glossary,
-- which reads as before.

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN persona_gender VARCHAR(20) NOT NULL DEFAULT 'feminine';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN speech_register VARCHAR(20) NOT NULL DEFAULT 'standard';

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN persona_age SMALLINT NULL;

-- Slang and expressions with their meaning, written by the user; capped to keep the prompt small.
ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN slang_notes VARCHAR(1000) NULL;

ALTER TABLE assistant.ast001_assistant_profile
ADD COLUMN explain_slang BOOLEAN NOT NULL DEFAULT false;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_persona_gender
CHECK (persona_gender IN ('feminine', 'masculine'));

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_speech_register
CHECK (speech_register IN ('formal', 'standard', 'casual'));

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_persona_age
CHECK (persona_age IS NULL OR persona_age BETWEEN 1 AND 120);

ALTER TABLE assistant.ast001_assistant_profile
DROP CONSTRAINT chk_ast001_persona_style;

ALTER TABLE assistant.ast001_assistant_profile
ADD CONSTRAINT chk_ast001_persona_style
CHECK (persona_style IN ('plain', 'witty', 'butler', 'sarcastic', 'buddy'));
