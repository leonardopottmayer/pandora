-- 20261203120004-insert-adm003-member-goals.up.sql

-- The member role follows every user module, Goals included.

INSERT INTO admin.adm003_role_permission (role_id, pattern)
VALUES ('019a5a00-0000-7000-8000-000000000002', 'goals.*')
ON CONFLICT DO NOTHING;
