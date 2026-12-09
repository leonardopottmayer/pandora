-- 20261216120013-update-wbd002-sticky-font-auto.down.sql

UPDATE whiteboards.wbd002_board_content c
SET document = jsonb_set(c.document, '{items}', (
		SELECT jsonb_agg(
			CASE WHEN i ->> 'type' = 'sticky' AND i -> 'style' ->> 'fontSize' = 'auto'
				THEN jsonb_set(i, '{style,fontSize}', '"m"')
				ELSE i
			END ORDER BY n)
		FROM jsonb_array_elements(c.document -> 'items') WITH ORDINALITY AS t(i, n))),
	version = c.version + 1,
	updated_at = current_timestamp
WHERE EXISTS (
	SELECT 1 FROM jsonb_array_elements(c.document -> 'items') AS t(i)
	WHERE i ->> 'type' = 'sticky' AND i -> 'style' ->> 'fontSize' = 'auto');
