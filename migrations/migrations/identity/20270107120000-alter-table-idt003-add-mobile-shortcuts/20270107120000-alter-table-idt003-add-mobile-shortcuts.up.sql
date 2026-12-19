-- 20270107120000-alter-table-idt003-add-mobile-shortcuts.up.sql
-- The phone's bottom bar: up to 4 screen keys of the web app, in order; NULL for the defaults.

ALTER TABLE identity.idt003_user_preferences
ADD COLUMN mobile_shortcuts TEXT[] NULL;
