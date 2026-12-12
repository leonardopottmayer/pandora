-- 20261219120003-update-communications-tars-outbox-message-event-names.down.sql
-- Back to the names Tars derived from the event type.

UPDATE communications.tars_outbox_message
SET event_type = CASE event_type
    WHEN 'channels.inbound-interaction-received' THEN 'inbound-interaction-received'
    WHEN 'channels.inbound-message-received' THEN 'inbound-message-received'
    WHEN 'channels.notify-user-requested' THEN 'notify-user-requested'
    WHEN 'channels.send-assistant-reply' THEN 'send-assistant-reply'
    WHEN 'channels.send-assistant-voice' THEN 'send-assistant-voice'
    WHEN 'channels.send-notification-requested' THEN 'send-notification-requested'
    WHEN 'identity.account-activated' THEN 'account-activated'
    WHEN 'identity.account-activation-requested' THEN 'account-activation-requested'
    WHEN 'identity.account-approval-requested' THEN 'account-approval-requested'
    WHEN 'identity.account-approved' THEN 'account-approved'
    WHEN 'identity.mfa-disabled' THEN 'mfa-disabled'
    WHEN 'identity.mfa-enabled' THEN 'mfa-enabled'
    WHEN 'identity.password-changed' THEN 'password-changed'
    WHEN 'identity.password-reset-requested' THEN 'password-reset-requested'
END
WHERE event_type IN (
    'channels.inbound-interaction-received',
    'channels.inbound-message-received',
    'channels.notify-user-requested',
    'channels.send-assistant-reply',
    'channels.send-assistant-voice',
    'channels.send-notification-requested',
    'identity.account-activated',
    'identity.account-activation-requested',
    'identity.account-approval-requested',
    'identity.account-approved',
    'identity.mfa-disabled',
    'identity.mfa-enabled',
    'identity.password-changed',
    'identity.password-reset-requested'
);
