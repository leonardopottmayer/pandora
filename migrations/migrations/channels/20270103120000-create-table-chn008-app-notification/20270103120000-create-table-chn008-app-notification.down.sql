-- 20270103120000-create-table-chn008-app-notification.down.sql

-- A row that held only "app" becomes a mute: without the channel there is nowhere left to send it.
UPDATE channels.chn005_notification_preference
SET channels = array_remove(channels, 'app');

DROP TABLE IF EXISTS channels.chn008_app_notification;
