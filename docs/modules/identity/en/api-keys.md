# API Keys

[← Back to index](../README.md) · Related: [Devices](devices.md), [Authentication](authentication.md), [Admin product plan](../../admin/en/product-plan.md)
· 🇧🇷 [Versão em português](../pt-BR/api-keys.md)

> **Status:** design approved (2026-12-05); K1 (backend), K2 (screen, `/account/api-keys`) and K3 (Admin › API keys, `/admin/api-keys`) built — §11.

---

## 1. What it is

An **API key** lets something other than the user's browser session call Pandora **on the user's
behalf**: an AI agent through the [MCP server](../../../architecture/en/mcp-server.md), a script or integration calling the REST API, an OData
client, and Pandora Desktop. Every one of them uses the **same kind of key**, managed on **one screen**.

A key:

- belongs to one user and acts **as** that user (every module keeps filtering by `UserId`);
- holds **at most the permissions its owner holds**: all of them, following the owner, or a chosen
  subset;
- can expire, can be revoked or rotated at any time, and is shown **once**;
- leaves a record of **every request** it makes.

[Devices](devices.md) become one kind of key: pairing Pandora Desktop creates a key of kind `desktop`.

### What it is not

- **Not OAuth.** Connecting claude.ai or ChatGPT through an OAuth consent screen is a later project;
  when it comes, each approved app becomes a key of kind `app` on this same screen.
- **Not a way to reach someone else's data.** A key never widens what its owner can see.
- **Not a channel switch.** A key is not limited to "MCP only" or "REST only": its permissions decide
  what it can do, wherever it is used.

---

## 2. Principles

1. **One key, every surface.** MCP, REST, OData and Desktop authenticate the same way: `X-Api-Key`.
2. **Never more than the owner.** Effective permissions of a request made with a key =
   owner's effective permissions **∩** the key's permissions. A key cannot be given a permission its
   owner lacks, and loses one the moment the owner does.
3. **Same checkpoint.** Keys go through the existing authorization gate (feature flag → permission).
   No endpoint needs a key-specific attribute.
4. **Account security stays with the session.** Whatever changes how the user signs in, or manages
   keys, refuses a key (§5.3). A leaked key cannot lock the owner out or mint more keys.
5. **Only hashes are stored.** The plaintext exists in the response that creates or rotates the key,
   never again.
6. **Everything is recorded.** Every request made with a key is logged, and kept.

---

## 3. Vocabulary

| Term | Meaning |
|---|---|
| **Key** | A row in `idt010_api_key` plus its secret (`pdk_…`). |
| **Kind** | What the key is for: `agent` (MCP, AI tools), `integration` (scripts, other systems, OData), `desktop` (created by pairing), `app` (reserved for OAuth). Kind is a label for the screen and the usage log; it never changes what the key may do. |
| **Access** | `full`: the key follows the owner's permissions, today's and future ones. `listed`: only the permissions in the key's list. |
| **Effective permissions** | What a request made with the key may do (§5.1). |
| **Usage log** | One row per request made with a key (`idt011_api_key_request`). |

---

## 4. The key

- Format: `pdk_` + 32 random bytes, base64url. The prefix is the one device keys already use, so
  existing Desktop installs keep working after the move to `idt010` (§9).
- Stored: SHA-256 of the whole key (`key_hash`) and a **hint** for the screen: the first 8 and the last
  4 characters (`pdk_a1B2…x9Yz`).
- Lifetime: no expiry, 30 days, 90 days, 1 year, or a chosen date. An expired key fails with **401**.
- **Rotate** replaces the secret and keeps everything else (name, permissions, log). The old secret
  fails at once. This is the answer to "I pasted it somewhere I shouldn't have".
- **Revoke** sets `revoked_at`; the key fails on its next request. Revoked keys leave the list; their
  rows and logs stay.

---

## 5. Authorization

### 5.1 Effective permissions

```
access = full   → effective = owner's effective permissions
access = listed → effective = owner's effective permissions ∩ key.permissions
```

The owner's effective permissions are the ones the Admin module already computes (roles ∪ allows −
denies, cached and invalidated on change). Feature flags apply before permissions, as for a session.

Enforcement is the tars **API key bound** on `IPermissionChecker` (`AddTarsApiKeyPermissionBound`, tars `ApiKeyClaims`): when the current principal carries
an `api_key_id` claim and the key is `listed`, `HasAsync` also requires the permission to be in the
key's list. Requests without a key (sessions, the Telegram bot, background jobs) are untouched.

### 5.2 Creating and editing

- A `listed` key may only be given permissions the owner holds **at that moment**; anything else is
  rejected with 422 (`Identity.ApiKeyPermissionNotHeld`).
- If the owner later loses a permission, the key keeps it in its list but cannot use it; the screen
  shows it struck through as "you no longer have this".
- `GET /identity/me` called with a key returns the **key's** effective permissions, so an agent can ask
  what it is allowed to do.

### 5.3 Which endpoints accept a key

The **default policy accepts a session or a key**. A key therefore reaches every endpoint its
permissions allow, with no per-endpoint opt-in (the current `DeviceAuthorization` opt-in goes away).

These stay **session-only** and answer 401 to a key:

| Area | Endpoints |
|---|---|
| Sign-in and tokens | `/identity/auth/*` (refresh, sign-out, password change) |
| Account security | MFA (`/identity/mfa/*`) |
| Keys themselves | `/identity/api-keys/*`, `/identity/devices` pairing |

Admin endpoints accept a key when the key holds the `admin.*` permission, like any other. Endpoints
guarded by `[Authorize]` alone, with no permission (preferences, `/identity/me`), accept any key of
their owner. A session-only endpoint names `SessionAuthorization.Scheme`.

### 5.4 Rate limit

Each key has its own budget, apart from its owner's session: the rate limit policies count a request made
with a key by key id instead of by user. The REST API uses the `api` policy (**300 requests per minute**
by default) and the MCP server the `mcp` policy (**600 per minute**), both under
`Pandora:RateLimiting:Policies`. Over the budget: **429** with `Retry-After`.

### 5.5 Safe retries

A client that may retry a write (a script on a flaky connection, an agent) sends an `Idempotency-Key` header with a
value of its own, such as a UUID, on `POST`, `PUT` and `PATCH`. The write runs once; a retry with the same key gets the
first answer back with `Idempotent-Replayed: true`, for 24 hours. Without the header nothing changes. See
[Tars wiring](../../../architecture/en/tars-wiring.md).

---

## 6. Usage log

Every request authenticated with a key writes one row: method, **operation**, status, duration, IP,
user agent, time. *Operation* is the route template (`GET /notes/pages/{id}`) or, for the MCP endpoint,
the tool name (`mcp notes_update_page`), so the log reads as "what the agent did", not as a wall of
`POST /mcp`.

- Written **after** the response is sent (`Response.OnCompleted`), in a scope of its own: the client
  never waits for its log row.
- Kept **forever**. The table is indexed by `(api_key_id, occurred_at desc)`.
  `ponytail: one unpartitioned table; partition by month or archive old rows when it grows past a few
  million rows.`
- `last_used_at` on the key is updated at most once every 5 minutes, as devices do today.

---

## 7. Screens

### 7.1 Settings › API keys (every user)

One list for all of the user's keys, Desktop included.

| Column | Content |
|---|---|
| Name | as typed; for Desktop, the computer's name and platform icon |
| Kind | Agent · Integration · Desktop · App |
| Access | "Everything I have" or "N permissions" |
| Last used | relative time, or "never" |
| Expires | date, "never", or a warning tag within 7 days |
| Actions | Usage · Edit · Rotate · Revoke |

**Create** (modal, as every form in Pandora; built in Account › API keys, `/account/api-keys`):

1. Name and kind (Agent or Integration; Desktop is created only by pairing).
2. Expiry.
3. Access: **Everything I have** (follows you) · **Read only** (every `*.read` you hold, as a fixed
   list) · **Choose**: a tree *module → resource → action*, showing only what the user holds, with a
   checkbox at each level.
4. After saving, a modal shows the key **once**, with a copy button and a note that it cannot be shown
   again. The MCP project adds "how to connect" snippets here.

**Edit**: name, expiry, access and permissions. The secret is not editable: use Rotate.

**Usage** (drawer): the key's log, newest first, filtered by status (all · errors ·
denied), paged with "load older". A period filter waits for a need.

The current **Devices** page is folded into this screen. Pandora Desktop's "Connect this computer"
flow stays as it is; it now creates a `desktop` key.

### 7.2 Admin › API keys

Every user's keys: owner, name, kind, access, last used, expiry. The admin can open a key's usage and
revoke it; the admin never sees a secret (none is stored). Guarded by `admin.keys.read` and
`admin.keys.manage`; each revocation is audited in `adm006`.

---

## 8. API

Under `/api/v{n}/identity`, session-only:

| Method | Route | What |
|---|---|---|
| GET | `/api-keys` | The user's active keys |
| POST | `/api-keys` | `{ name, kind, expiresAt?, access, permissions[] }` → `{ key, secret }` |
| PATCH | `/api-keys/{id}` | name, expiry, access, permissions |
| POST | `/api-keys/{id}/rotate` | → `{ key, secret }` |
| DELETE | `/api-keys/{id}` | Revoke |
| GET | `/api-keys/{id}/requests?status&before&limit` | Usage log, paged by cursor (`before` = the last `occurredAt` seen; `status` = `errors` or `denied`) |

Under `/api/v{n}/admin`:

| Method | Route | Permission |
|---|---|---|
| GET | `/api-keys` | `admin.keys.read` |
| GET | `/api-keys/{id}/requests` | `admin.keys.read` |
| DELETE | `/api-keys/{id}` | `admin.keys.manage` |

The identity routes need no permission, like devices and preferences: they are session-only and every
user manages their own keys. Another user's key answers 404 there. New permissions (K3):
`admin.keys.read`, `admin.keys.manage`.

---

## 9. Data model

### idt010_api_key

| Column | Type | Notes |
|---|---|---|
| `id` | uuid | PK, `uuid_generate_v7()` |
| `user_id` | uuid | owner, FK `idt001` |
| `name` | varchar(100) | |
| `kind` | varchar(20) | `agent` · `integration` · `desktop` · `app` (check) |
| `key_hash` | varchar(64) | SHA-256 hex, unique |
| `key_hint` | varchar(20) | `pdk_a1B2…x9Yz` |
| `access` | varchar(10) | `full` · `listed` (check) |
| `permissions` | text[] | empty when `full` |
| `expires_at` | timestamptz | null = never |
| `last_used_at` | timestamptz | |
| `revoked_at` | timestamptz | |
| `created_at`, `updated_at` | timestamptz | |

Index: `(user_id) where revoked_at is null`.

### idt011_api_key_request

| Column | Type | Notes |
|---|---|---|
| `id` | uuid | PK |
| `api_key_id` | uuid | FK `idt010` |
| `user_id` | uuid | denormalized for the admin view |
| `method` | varchar(10) | |
| `operation` | varchar(200) | route template or `mcp <tool>` |
| `status` | smallint | |
| `duration_ms` | integer | |
| `ip` | varchar(45) | |
| `user_agent` | varchar(300) | truncated |
| `occurred_at` | timestamptz | |

Index: `(api_key_id, occurred_at desc)`.

### Moving devices

`idt009_device` keeps what describes the computer (name, platform, form) and gains `api_key_id`
(FK `idt010`). New migrations only, never editing the existing ones:

1. **Release N:** create `idt010` and `idt011`; for each device, insert a `desktop` key with the same
   `key_hash`, `last_seen_at → last_used_at`, `revoked_at`, `access = listed`,
   `permissions = {files.roots.read, files.scans.run}` (what the Files agent's commands require); set `idt009.api_key_id`. The old columns stay, unused, so the
   release can be rolled back.
2. **Release N+1:** drop `idt009.key_hash`, `scopes`, `last_seen_at`, `revoked_at`.

The Files agent endpoints keep `DeviceAuthorization.Policy` (a key that belongs to a device, since the
agent's config is per computer); what the agent may do there comes from the key's permissions, like any
key. Device scopes and the `device-scope:` policies are gone.

---

## 10. Errors

| Case | Answer |
|---|---|
| Unknown, revoked or expired key | 401 |
| Key on a session-only endpoint | 401 |
| Permission missing (owner or key) | 403 `authorization.denied` |
| Feature off | 404 |
| Over the rate limit | 429 + `Retry-After` |
| Creating/editing with a permission the owner lacks | 422 `Identity.ApiKeyPermissionNotHeld` |

---

## 11. Phases

| Phase | Scope | Done when |
|---|---|---|
| **K1** | Backend: `idt010`/`idt011`, the validator reading `idt010`, default policy accepting keys, session-only list, permission decorator, usage log writer, rate limit, `/identity/api-keys` endpoints and the device move (step 1) | Integration tests in §12 green; a paired Desktop keeps scanning without re-pairing |
| **K2** | Frontend: Settings › API keys (list, create, edit, rotate, revoke, usage), Devices folded in, Desktop pairing creating a `desktop` key | Checked in the browser; a key made on the screen calls the API with `curl` |
| **K3** | Admin › API keys + `admin.keys.*` | Admin lists, opens usage and revokes another user's key |
| later | Drop the old `idt009` columns (step 2) | One release after K1 is in prod |

---

## 12. Tests that pin the design

- A key with access `full` gets 200 where its owner does; with `listed` it gets 403 outside its list.
- Removing a permission from the owner's role makes the key get 403 at once (cache invalidation).
- Creating a key with a permission the owner lacks → 422.
- Expired, revoked and rotated-away keys → 401; the rotated key works.
- Every session-only endpoint answers 401 to a key.
- Every request with a key writes one usage row with the right operation and status; a session
  request writes none.
- The 301st REST request (601st MCP request) in a minute → 429.
- A device key that existed before the migration still authenticates and reaches the Files agent.
- Another user's key → 404 on `/identity/api-keys/{id}`; the admin route sees it.

---

## 13. Out of scope (for now)

- OAuth and connected apps (its own project; reuses `kind = app`).
- Restricting a key to IP ranges.
- Notifying the owner before a key expires.
- Limiting a key to one surface (MCP only, REST only).
