-- 20261216120013-update-wbd002-sticky-font-auto.up.sql

-- Whiteboards 2 W1 D3: every sticky note fits its text. Sets style.fontSize to "auto" on each sticky note of every
-- board and template, keeping the item order; a document that changed gets a new version.

UPDATE whiteboards.wbd002_board_content c
SET document = jsonb_set(c.document, '{items}', (
		SELECT jsonb_agg(
			CASE WHEN i ->> 'type' = 'sticky'
				THEN i || jsonb_build_object('style', COALESCE(i -> 'style', '{}'::jsonb) || '{"fontSize": "auto"}'::jsonb)
				ELSE i
			END ORDER BY n)
		FROM jsonb_array_elements(c.document -> 'items') WITH ORDINALITY AS t(i, n))),
	version = c.version + 1,
	updated_at = current_timestamp
WHERE EXISTS (
	SELECT 1 FROM jsonb_array_elements(c.document -> 'items') AS t(i)
	WHERE i ->> 'type' = 'sticky' AND (i -> 'style' ->> 'fontSize') IS DISTINCT FROM 'auto');
