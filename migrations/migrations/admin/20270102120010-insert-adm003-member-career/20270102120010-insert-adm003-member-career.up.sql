-- 20270102120010-insert-adm003-member-career.up.sql

-- The member role follows every user module, Career included.

INSERT INTO admin.adm003_role_permission (role_id, pattern)
VALUES ('019a5a00-0000-7000-8000-000000000002', 'career.*')
ON CONFLICT DO NOTHING;
