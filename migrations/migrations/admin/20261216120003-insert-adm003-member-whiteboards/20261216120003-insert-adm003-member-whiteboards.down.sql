-- 20261216120003-insert-adm003-member-whiteboards.down.sql

DELETE FROM admin.adm003_role_permission
WHERE role_id = '019a5a00-0000-7000-8000-000000000002' AND pattern = 'whiteboards.*';
