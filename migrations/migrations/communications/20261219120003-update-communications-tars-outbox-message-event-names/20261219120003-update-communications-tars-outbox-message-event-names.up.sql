-- 20261219120003-update-communications-tars-outbox-message-event-names.up.sql
-- Tars now requires an explicit event name (area.event-name). Rows written before carry the name
-- Tars derived from the type, which the relay no longer resolves: rename them so pending rows still dispatch.

UPDATE communications.tars_outbox_message
SET event_type = CASE event_type
    WHEN 'inbound-interaction-received' THEN 'channels.inbound-interaction-received'
    WHEN 'inbound-message-received' THEN 'channels.inbound-message-received'
    WHEN 'notify-user-requested' THEN 'channels.notify-user-requested'
    WHEN 'send-assistant-reply' THEN 'channels.send-assistant-reply'
    WHEN 'send-assistant-voice' THEN 'channels.send-assistant-voice'
    WHEN 'send-notification-requested' THEN 'channels.send-notification-requested'
    WHEN 'account-activated' THEN 'identity.account-activated'
    WHEN 'account-activation-requested' THEN 'identity.account-activation-requested'
    WHEN 'account-approval-requested' THEN 'identity.account-approval-requested'
    WHEN 'account-approved' THEN 'identity.account-approved'
    WHEN 'mfa-disabled' THEN 'identity.mfa-disabled'
    WHEN 'mfa-enabled' THEN 'identity.mfa-enabled'
    WHEN 'password-changed' THEN 'identity.password-changed'
    WHEN 'password-reset-requested' THEN 'identity.password-reset-requested'
END
WHERE event_type IN (
    'inbound-interaction-received',
    'inbound-message-received',
    'notify-user-requested',
    'send-assistant-reply',
    'send-assistant-voice',
    'send-notification-requested',
    'account-activated',
    'account-activation-requested',
    'account-approval-requested',
    'account-approved',
    'mfa-disabled',
    'mfa-enabled',
    'password-changed',
    'password-reset-requested'
);
