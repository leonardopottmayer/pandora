# Notification center: spec

[Project](README.md) · [Projects](../README.md)

> Started 2026-12-19. First consumer: the Career import (C2).

## 1. What it does

- A **bell** in the top bar with the unread count. It opens a dropdown with the user's latest
  notifications; each one can carry a link to the screen and record it is about.
- **In the app** becomes a channel next to email and Telegram, with the same per-category preferences.
- **Long processes** (an import read by AI, a generation) show up as **one notification that changes in
  place**: "Import started" → "Reading with AI (2/3)" → "Import done: 14 drafts, review". Email and
  Telegram get only the end (done or failed), with the link, following the user's preferences.
- **Live progress on the screen that started it.** While the user stays there, the screen shows the
  steps as they happen; after leaving, the bell is where the process is followed.
- Pushed by the server over **Server-Sent Events** (Tars `Web.Realtime`), one connection per signed-in
  tab. No polling.

### What it is not

- Not a job runner. Each module runs its own long work and keeps its own state (the Career import's
  status lives in `car012_import`); this project gives it a way to report progress and the end.
- Not a replacement for email/Telegram delivery: the durable queue (`chn006`) stays as it is.

## 2. Decisions

| # | Decision | Chosen |
|---|---|---|
| N-D1 | Where it lives | **In Channels.** "In the app" is a channel (`app`); preferences, quiet hours and templates work as for the others. No new module. |
| N-D2 | Transport | **SSE through Tars `Web.Realtime`**, in-memory backplane and replay store (one instance). WebSocket is not needed: the browser sends nothing back on it. |
| N-D3 | Credentials on the stream | **`fetch` with the `Authorization` header** reading the stream, not `EventSource` (which cannot send headers). No token in the URL, so none in the logs. |
| N-D4 | Processes | **One notification per process, updated in place**, keyed by the process (`career.import:{id}`). Steps update it and the screen; only the end goes to email/Telegram. |
| N-D5 | Reporting API | **A port in `Channels.Abstractions`** (`IProcessNotifier`), called in-process, so steps reach the screen at once. Plain notifications keep using `NotifyUserRequested` through the outbox. |
| N-D6 | Links | A path inside the app (`/carreira/caixa?import=…`). Email and Telegram prefix it with `Pandora:Channels:AppBaseUrl`, fed by `APP_BASE_URL` like the other URLs in `docker-compose.yml`. |
| N-D7 | Retention | **Kept forever.** Every notification stays as the user's history; the user can delete one. Process steps are not kept, only the latest state of each process. |

## 3. Data

`chn008_app_notification`, one row per notification shown in the app:

| Column | Notes |
|---|---|
| `id`, `user_id`, `created_at`, `updated_at` | as usual |
| `category` | the delivery category (`career.import`, `agenda.reminder`…) |
| `process_key` | null for a plain notification; the process key otherwise, unique per user |
| `state` | null for a plain notification; `running`, `done`, `failed` for a process |
| `step`, `steps` | int, both null when the process has no count |
| `title`, `body` | rendered text, in the user's locale |
| `link` | app path, nullable |
| `read_at` | null = unread. A process that changes state is marked unread again |

Indexes: `(user_id, created_at desc)` for the list, partial on `read_at is null` for the count,
unique `(user_id, process_key)` where `process_key` is not null.

`chn005_notification_preference.channels` accepts `app`. With no row, a category goes to every usable
channel (today's rule), and `app` is always usable, so the bell gets everything by default.

## 4. Rules

### 4.1 Plain notifications

- `NotifyUserRequested` resolves `app` like the other channels. Instead of a `chn006` row, `app` writes a
  `chn008` row and pushes `notifications.changed` to the user. The row's id is the event's correlation id,
  so a redelivered event writes it once.
- Templates get an `app` variant per key and locale (`<key>.app.<locale>.txt`): first line the title,
  the rest the body. The template catalog fails startup when one is missing, as for the other channels.
  The contract gains no link: plain notifications have none, only processes do.
- Quiet hours do **not** apply to `app`: the bell is silent by nature.
- Security notifications (`identity.*`) stay email-only, as today.
- The test send works for `app` too: it writes a "test notification" row in the bell.

### 4.2 Processes

```csharp
public interface IProcessNotifier
{
    Task StartAsync(Guid userId, string category, string processKey, string templateKey,
        IReadOnlyDictionary<string, string> payload, string? link = null, int? steps = null, CancellationToken ct = default);
    Task StepAsync(Guid userId, string processKey, string templateKey,
        IReadOnlyDictionary<string, string> payload, int? step = null, CancellationToken ct = default);
    Task FinishAsync(Guid userId, string processKey, bool succeeded, string templateKey,
        IReadOnlyDictionary<string, string> payload, string? link = null, CancellationToken ct = default);
}
```

Every call renders the template's `app` variant in the user's language and pushes `notifications.changed`.

- `Start` creates (or resets) the row in `running`, unread.
- `Step` updates text and count. Steps are not stored as history; the row holds the latest, and its read
  state does not change.
- `Finish` sets `done`/`failed`, marks the row unread, keeps the start's link unless a new one is given,
  and queues the same template for the category's other channels (`app` excluded: the row is already the
  app notification), with `link` in the payload as an absolute URL. Preferences and quiet hours apply there.
- A step or end for a process never started is ignored.
- A process row always shows in the bell, even when the category is turned off for `app`: the screen
  that runs the process reads it.
- A process left `running` by a restart is the module's to close: the module that owns the work marks
  it failed on startup and calls `Finish`.

### 4.3 The stream

- `GET /api/v1/events` (SSE), signed-in only. Messages, all for the connection's user:
  - `notifications.changed` — `{ notification, unread }`, for a new row and for every process change;
    a screen following a process filters by `processKey`;
  - `notifications.read` — `{ ids, unread }` (`ids` null = all), so other tabs follow;
  - `notifications.deleted` — `{ id, unread }`.
- After a dropped connection the client refetches the bell's list rather than replaying with
  `Last-Event-ID`: one request, and nothing depends on how long the server keeps old messages.
- The token's expiry closes the stream; the client refreshes the token with the existing refresh flow
  and reconnects with backoff (1 s, 2 s, 5 s, then every 15 s).
- nginx: `location = /api/v1/events` gets `proxy_buffering off` and a one-hour read timeout.

## 5. API and MCP

Under `/api/v1/channels/app-notifications`:

- `GET ?before=&take=` — newest first, with the unread count;
- `POST read` (`ids`) and `POST read-all`;
- `DELETE {id}`.

Permissions: the existing `channels.notifications.read` (list) and `channels.notifications.update` (read,
delete); no new permission. MCP: `channels_list_app_notifications` and `channels_mark_app_notifications_read`;
their descriptions explain the bell, so no guide topic is needed.

## 6. Screens

- **Bell** in the top bar, left of the theme button: badge with the unread count (99+). The dropdown
  (360 px) lists the latest 20: icon by state (spinner while running, check, error), title, body in two
  lines, relative time, and a link. Clicking marks it read and opens the link. "Mark all as read" at the
  top; "See all" at the bottom opens the history. Below `sm` the panel would not fit beside the bell, so
  the bell opens the history instead.
- **History**: the existing Notifications settings page gets an "In the app" tab with the full list,
  paged.
- **Preferences**: the per-category table gets the "App" column, and the channels list an "In the app"
  row with a test send.
- **`useProcess(key)`** for screens: the process's row from the bell's latest page, which the stream keeps
  current, so a reload resumes. A process older than the latest 20 reads as null; the screen still has
  its own record.

## 7. Steps

| Step | What | Done when |
|---|---|---|
| N1 | Backend: `app` channel, `chn008`, `IProcessNotifier`, SSE endpoint, API, templates, MCP, tests | a test notification and a fake process reach an SSE client and the list |
| N2 | Frontend: SSE client, bell and dropdown, history tab, App column, `useProcess`, tests; stable docs | the user sees "Send test" and a fake process arrive in the bell without reloading |

The Career import (C2) is the first real process. Retrofitting other long work (the Finances import,
Study card generation) is listed for later.

## 8. Testing

- Unit: template catalog with `app`, process state changes (start, steps, end, restart).
- Integration: `NotifyUserRequested` writes `chn008` and still enqueues email/Telegram; a process start →
  step → finish pushes the events in order to a connected SSE client and sends email/Telegram only at
  the end; reading in one request updates the count; another user's ids are not found; MCP coverage and
  `ApiDocsTests`.
- Frontend: the bell's count and dropdown, mark read, reconnect after expiry, `useProcess` stops on
  unmount.
