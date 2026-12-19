-- 20270102120010-insert-adm003-member-career.down.sql

DELETE FROM admin.adm003_role_permission
WHERE role_id = '019a5a00-0000-7000-8000-000000000002' AND pattern = 'career.*';
