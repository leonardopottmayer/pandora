# API Reference

[← Back to index](../README.md) · Related: [Authentication](authentication.md), [MFA](mfa.md)

Base path: **`/api/v{version}/identity`**. Auth entry points are **anonymous**; account, preferences
and MFA management require a valid access token. **user** = a session or an [API key](api-keys.md)
(`X-Api-Key`); **session** = the access token only, a key gets 401. Errors are mapped from typed `Result` failures, with
**uniform** messages where account existence must not leak.

---

## Auth — `/identity/auth`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/auth/signup` | anon | Create an account (unconfirmed); publish `AccountActivationRequested`. |
| POST | `/auth/signin` | anon | Verify password; issue tokens, **or** an MFA challenge if MFA is on. |
| POST | `/auth/activate` | anon | Consume the activation token; confirm the email. |
| POST | `/auth/password/forgot` | anon | Publish `PasswordResetRequested` (uniform response). |
| POST | `/auth/password/reset` | anon | Consume the reset token; set a new password. |
| POST | `/auth/password/change` | session | Change password (verifies the current one). |
| POST | `/auth/refresh` | anon | Rotate: consume the refresh token, issue a new access + refresh pair. |
| POST | `/auth/signout` | session | Consume the current refresh token. |
| POST | `/auth/passkey/options` | anon | Start a passkey sign-in → `{ ceremonyId, options }`. |
| POST | `/auth/passkey` | anon | `{ ceremonyId, response }` → tokens, never an MFA challenge. Every refusal is 401 `Identity.InvalidCredentials`. |

## Current user — `/identity`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/me` | user | The signed-in user's profile. |

## MFA — `/identity/mfa`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/mfa/status` | session | Is MFA enabled, plus the count of unused recovery codes. |
| POST | `/mfa/setup` | session | Generate + store (encrypted) a TOTP secret; return provisioning data. |
| POST | `/mfa/enable` | session | Confirm a TOTP code; enable MFA; return recovery codes once; publish `MfaEnabled`. |
| POST | `/mfa/disable` | session | Disable MFA (re-verifying a factor); publish `MfaDisabled`. |
| POST | `/mfa/recovery-codes` | session | Regenerate recovery codes. |
| POST | `/mfa/challenge` | anon | Exchange a sign-in MFA challenge + TOTP/recovery code for tokens. |

## Preferences — `/identity/preferences`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/preferences` | user | Read the user's preferences. |
| PUT | `/preferences` | user | Upsert theme / language / time zone / week start / palette / accent color / mobile shortcuts. |

## Devices — `/identity/devices`

See [Devices](devices.md). `device` = the `X-Api-Key` of a paired device; a session never satisfies it. Pairing, listing and revoking are session only.

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/devices` | session | The user's active devices, newest first. |
| POST | `/devices` | session | Pair a device `{ name, platform, form }` → `{ device, key }` (the key, once: a `desktop` API key). |
| DELETE | `/devices/{id}` | session | Revoke; the key fails from the next request. 404 for another user's device. |
| GET | `/devices/me` | device | The calling device itself. |

## API keys — `/identity/api-keys`

See [API Keys](api-keys.md). Session only: a key gets 401 here.

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/api-keys` | session | The user's active keys (devices' included), newest first. |
| POST | `/api-keys` | session | `{ name, kind, access, permissions[], expiresAt? }` → `{ key, secret }` (the secret, once). `kind`: `agent` \| `integration`; `access`: `full` \| `listed`. 422 `Identity.ApiKeyPermissionNotHeld` for a permission the user lacks. |
| PATCH | `/api-keys/{id}` | session | `{ name, access, permissions[], expiresAt? }`. |
| POST | `/api-keys/{id}/rotate` | session | New secret → `{ key, secret }`; the old one fails at once. |
| DELETE | `/api-keys/{id}` | session | Revoke (a device's key revokes the device too). |
| GET | `/api-keys/{id}/requests?status&before&limit` | session | Usage log, newest first; `status` = `errors` \| `denied`; `before` = cursor. |

---

## Passkeys — `/identity/passkeys`

See [Passkeys](passkeys.md). Session only.

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/passkeys` | session | The user's passkeys: `id, name, backedUp, createdAt, lastUsedAt`. |
| POST | `/passkeys/registration/options` | session | `{ password }` → `{ ceremonyId, options }`. |
| POST | `/passkeys/registration` | session | `{ ceremonyId, response, name }` → the passkey; publish `PasskeyAdded`. 409 `Tars.Passkey.CredentialExists` for one already stored. |
| PATCH | `/passkeys/{id}` | session | Rename `{ name }`. |
| DELETE | `/passkeys/{id}` | session | `{ password }` in the body; remove; publish `PasskeyRemoved`. |

---

## Contracts (in-process events)

Published for [Channels](../../channels/en/overview.md) to turn into email:

`AccountActivationRequested`, `AccountActivated`, `PasswordResetRequested`, `PasswordChanged`,
`MfaEnabled`, `MfaDisabled`, `PasskeyAdded`, `PasskeyRemoved`.
