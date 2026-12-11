-- 20261217120011-insert-adm003-member-whiteboards.up.sql

-- The member role follows every user module, Whiteboards included.

INSERT INTO admin.adm003_role_permission (role_id, pattern)
VALUES ('019a5a00-0000-7000-8000-000000000002', 'whiteboards.*')
ON CONFLICT DO NOTHING;
