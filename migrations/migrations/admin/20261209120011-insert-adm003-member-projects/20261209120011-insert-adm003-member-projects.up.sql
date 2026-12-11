-- 20261209120011-insert-adm003-member-projects.up.sql

-- The member role follows every user module, Projects included.

INSERT INTO admin.adm003_role_permission (role_id, pattern)
VALUES ('019a5a00-0000-7000-8000-000000000002', 'projects.*')
ON CONFLICT DO NOTHING;
