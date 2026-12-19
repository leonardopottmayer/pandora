-- 20270107120000-alter-table-idt003-add-mobile-shortcuts.down.sql

ALTER TABLE identity.idt003_user_preferences
DROP COLUMN mobile_shortcuts;
