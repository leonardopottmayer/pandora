# API Reference

[← Back to index](../README.md) · Related: [Inbound & Linking](inbound-and-linking.md)

Base path: **`/api/v{version}/channels`**. All endpoints are authenticated and scoped to the token's
user. The inbound Telegram traffic does **not** arrive here — it is ingested by the long-polling
background service, not an HTTP endpoint. Errors are mapped from typed `Result` failures.

---

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| GET | `/` | The user's addresses (linked or disabled), for the settings screen. |
| POST | `/{channel}/link` | Start the linking handshake; returns the deep link the user taps. |
| DELETE | `/{channel}/link` | Forget the address on this channel. |
| POST | `/{channel}/test` | Queue a test message to the user's own address on this channel. |
| GET | `/notifications` | Delivery history, newest first — filterable by status, channel, category, date; paged. |
| GET | `/preferences` | The user's channel choices per category. |
| PUT | `/preferences/{category}` | Set the channels a category goes out on (empty list mutes; unknown channels rejected). |
| GET | `/notification-settings` | The user's cross-category settings (quiet hours). |
| PUT | `/notification-settings` | Set quiet hours (enable/disable, window, behaviour). |
| GET | `/app-notifications?before=&take=` | The bell, newest first (20 by default, 100 at most), with the unread count. |
| POST | `/app-notifications/read` | Mark the given `ids` as read; answers the unread count left. |
| POST | `/app-notifications/read-all` | Mark every notification as read. |
| DELETE | `/app-notifications/{id}` | Delete one notification; answers the unread count left. |

The bell's changes also arrive on `GET /api/v1/events` (Server-Sent Events, signed-in only); see
[Outbound & Templates §7](outbound-and-templates.md#7-the-bell-app). Permissions: the list needs
`channels.notifications.read`; reading and deleting need `channels.notifications.update`.

### GET `/`

Returns the user's `chn001` rows: channel, address, verified/enabled flags, metadata — the settings
list.

### POST `/{channel}/link`

For Telegram, returns `{ url, expiresAt }`: `url` is the `https://t.me/<bot>?start=<token>` deep link
the user taps (the plaintext token travels only inside it, never as a separate field); `expiresAt` is
when the handshake expires. The chat id arrives later, from Telegram, carrying the token this issued.

### DELETE `/{channel}/link`

Removes the `chn001` address for the channel.

### POST `/{channel}/test`

Enqueues a test notification to the user's own verified address on the channel — the "did linking
work?" check. For `app` it writes a test row in the bell.

### GET `/notifications?status=&channel=&category=&from=&to=&skip=&take=`

The delivery history read (`GetDeliveryHistory`), backed by `ix_chn006_user_created_at`. Answers "did
my reminder actually go out?".

### GET `/preferences`

Returns the user's `chn005` preferences per category.

### PUT `/preferences/{category}`

```json
{ "channels": ["telegram", "email"] }
```

Sets the ordered channel list for a category. An empty list mutes it; unknown channels are rejected.
`identity.*` categories are mandatory and not settable.

### GET `/notification-settings`

Returns the user's `chn007` settings. When quiet hours are off the time/behaviour fields are null:

```json
{ "quietHoursEnabled": false, "quietHoursStart": null, "quietHoursEnd": null, "quietHoursBehaviour": null }
```

### PUT `/notification-settings`

```json
{ "quietHoursEnabled": true, "quietHoursStart": "22:00", "quietHoursEnd": "07:00", "quietHoursBehaviour": "suppress" }
```

Sets the global quiet-hours window. Times are `HH:mm` wall-clock **in the user's own time zone**; the
end may be earlier than the start (the window wraps past midnight). `quietHoursBehaviour` is
`suppress` (drop the delivery) or `deliver-anyway` (keep the window on record but still send). With
`quietHoursEnabled: false` the window is cleared and the other fields are ignored. Equal start and end
is rejected. Quiet hours never apply to `identity.*` (security) notifications.

---

## Contracts (in-process events)

Not HTTP, but the module's public surface on the bus:

| Direction | Event | Meaning |
|---|---|---|
| in | `NotifyUserRequested` | Caller-owned notification with buttons (agenda.*, assistant.*). |
| in | `SendNotificationRequested` | Ad-hoc addressed send. |
| in | Identity facts (`PasswordResetRequested`, `AccountActivationRequested`, `MfaEnabled`, …) | Mapped to templates by this module's subscribers. |
| out | `InboundInteractionReceived` | An inline-button tap, routed to the owning module. |
| out | `InboundMessageReceived` | A text/voice message, for Assistant. |
| out | `UserChannelDisabled` | A channel disabled after a permanent failure. |
