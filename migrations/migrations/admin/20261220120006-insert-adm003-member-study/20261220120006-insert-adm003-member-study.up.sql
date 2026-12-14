-- 20261220120006-insert-adm003-member-study.up.sql

-- The member role follows every user module, Study included.

INSERT INTO admin.adm003_role_permission (role_id, pattern)
VALUES ('019a5a00-0000-7000-8000-000000000002', 'study.*')
ON CONFLICT DO NOTHING;
