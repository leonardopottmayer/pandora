# Data Model

[← Back to index](../README.md) · Related: [Architecture](architecture.md), [Authentication](authentication.md)

PostgreSQL schema **`identity`**. Conventions: PK `uuid DEFAULT uuid_generate_v7()`, `TIMESTAMPTZ`
timestamps, named constraints, enums as `VARCHAR` + `CHECK`. Secrets are never stored in the clear —
tokens as SHA-256 **hashes**, the MFA secret **encrypted**.

Migrations live in `migrations/migrations/identity/`.

## Table catalog

| # | Table | Contents |
|---|---|---|
| idt001 | `user` | The account |
| idt002 | `stored_refresh_token` | Rotating, single-use refresh tokens |
| idt003 | `user_preferences` | Per-user UI + scheduling defaults |
| idt004 | `account_activation_token` | Email activation tokens |
| idt005 | `password_reset_token` | Password reset tokens |
| idt006 | `mfa_credential` | Encrypted TOTP secret |
| idt007 | `mfa_recovery_code` | Single-use backup codes |
| idt008 | `mfa_challenge` | Sign-in step-up challenge tokens |
| idt009 | `device` | Paired computers (each points to its key) |
| idt010 | `api_key` | API keys: hash, kind, access, permissions, expiry |
| idt011 | `api_key_request` | Usage log of every request made with a key |
| idt012 | `passkey` | Passkeys: credential id, public key, counter, name |

---

## idt001_user

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `name` | varchar(150) NOT NULL | |
| `username` | varchar(50) NOT NULL | **unique** (`uq_idt001_username`) |
| `email` | varchar(255) NOT NULL | **unique** (`uq_idt001_email`) |
| `password_hash` | text NOT NULL | Argon2id |
| `email_confirmed_at` | timestamptz NULL | set on activation |
| `disabled_at` | timestamptz NULL | soft disable |
| `awaiting_approval_since` | timestamptz NULL | activated while approval was required; cleared on approval |
| `mfa_enabled` | bool DEFAULT false | drives the sign-in challenge |
| `last_sign_in_at` / `last_password_changed_at` | timestamptz NULL | |
| `created_by/created_at/updated_by/updated_at` | | audit; `created_by`/`updated_by` FK back to `idt001` |

## idt002_stored_refresh_token

Backs the Tars `IRefreshTokenService`. The token is stored **hashed** and is single-use.

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `key` | varchar(100) NOT NULL | **unique** (`uq_idt002_key`) — the token identifier |
| `token_hash` | varchar(64) NOT NULL | SHA-256 of the token |
| `subject` | varchar(100) NOT NULL | the user |
| `claims_json` | text NOT NULL | claims snapshot re-issued on refresh |
| `expires_at` | timestamptz NOT NULL | |
| `metadata_json` | text NULL | e.g. device/agent metadata |
| `consumed_at` | timestamptz NULL | set on rotation; a consumed token cannot refresh again |

## idt003_user_preferences

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | **unique** (`uq_idt003_user_id`); FK → idt001 `ON DELETE CASCADE` |
| `theme` | varchar(20) NOT NULL | `light \| dark \| system` (`chk_idt003_theme`) |
| `language` | varchar(10) DEFAULT 'en' | `pt-BR \| en` (`chk_idt003_language`) |
| `time_zone` | varchar(64) DEFAULT 'America/Sao_Paulo' | IANA |
| `palette` | varchar(20) DEFAULT 'default' | `default \| claude \| reddit` (`chk_idt003_palette`) |
| `accent_color` | varchar(7) NULL | `#rrggbb`; null is the palette's own |
| `mobile_shortcuts` | text[] NULL | The phone's bottom bar: screen keys of the web client, in order; null is the defaults |
| `week_starts_on` | varchar(10) DEFAULT 'sunday' | `sunday…saturday` (`chk_idt003_week_starts_on`) |

## idt004_account_activation_token / idt005_password_reset_token

Same shape — a single-use, hashed, expiring token tied to a user.

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid → idt001 | `ON DELETE CASCADE` |
| `token_hash` | varchar(64) NOT NULL | **unique** |
| `expires_at` | timestamptz NOT NULL | |
| `consumed_at` | timestamptz NULL | single use |

## idt006_mfa_credential

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | **unique** (`uq_idt006_user_id`); FK → idt001 `ON DELETE CASCADE` |
| `secret_cipher` | text NOT NULL | the TOTP secret, **encrypted** |
| `confirmed_at` | timestamptz NULL | set when enrolment is confirmed |
| `last_used_step` | bigint NULL | the last 30-second step a code was accepted for (no replay) |
| `created_at` | timestamptz | |

## idt007_mfa_recovery_code

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; index `ix_idt007_user_id` |
| `code_hash` | varchar(64) NOT NULL | **unique** |
| `consumed_at` | timestamptz NULL | single use |
| `created_at` | timestamptz | |

## idt008_mfa_challenge

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; index `ix_idt008_user_id` |
| `token_hash` | varchar(64) NOT NULL | **unique** |
| `expires_at` | timestamptz NOT NULL | short-lived |
| `consumed_at` | timestamptz NULL | single use — exchanged for the access token |

## idt009_device

A paired computer; its key lives in idt010 — see [Devices](devices.md).

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; index `ix_idt009_user_id` |
| `name` | varchar(100) NOT NULL | e.g. the computer's name |
| `platform` | varchar(20) NOT NULL | `chk_idt009_platform`: `windows` \| `linux` \| `macos` \| `android` \| `ios` |
| `form` | varchar(20) NOT NULL | `chk_idt009_form`: `desktop` \| `headless` \| `mobile` |
| `api_key_id` | uuid NULL | FK → idt010 `ON DELETE CASCADE`; unique `uq_idt009_api_key_id`; the device's `desktop` key (set for every row) |
| `created_at` | timestamptz NOT NULL | |
| `revoked_at` | timestamptz NULL | set on revoke, together with the key's |
| `key_hash`, `scopes`, `last_seen_at` | — | **unused** since the move to idt010 (2026-12-08); `key_hash` became nullable. Dropped one release later. |

## idt010_api_key

A key that calls the API on its owner's behalf — see [API Keys](api-keys.md).

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | owner; FK → idt001 `ON DELETE CASCADE`; index `ix_idt010_user_id_active` (non-revoked) |
| `name` | varchar(100) NOT NULL | |
| `kind` | varchar(20) NOT NULL | `chk_idt010_kind`: `agent` \| `integration` \| `desktop` \| `app` |
| `key_hash` | varchar(64) NOT NULL | SHA-256 of the secret; **unique** |
| `key_hint` | varchar(20) NOT NULL | `pdk_a1B2…x9Yz`; `pdk_…` for keys moved from idt009 |
| `access` | varchar(10) NOT NULL | `chk_idt010_access`: `full` \| `listed` |
| `permissions` | text[] NOT NULL | the list of a `listed` key; empty for `full`; default `{}` |
| `expires_at` | timestamptz NULL | null = never |
| `last_used_at` | timestamptz NULL | refreshed at most every 5 min |
| `revoked_at` | timestamptz NULL | the key stops working |
| `created_at`, `updated_at` | timestamptz NOT NULL | |

## idt011_api_key_request

The usage log: one row per request made with a key, kept forever.

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `api_key_id` | uuid NOT NULL | FK → idt010 `ON DELETE CASCADE`; index `ix_idt011_api_key_id_occurred_at` (`occurred_at DESC`) |
| `user_id` | uuid NOT NULL | the owner, for the admin view |
| `method` | varchar(10) NOT NULL | |
| `operation` | varchar(200) NOT NULL | route template (`/api/v{version:apiVersion}/goals`) |
| `status` | smallint NOT NULL | |
| `duration_ms` | integer NOT NULL | |
| `ip` | varchar(45) NULL | |
| `user_agent` | varchar(300) NULL | truncated |
| `occurred_at` | timestamptz NOT NULL | |

---

## idt012_passkey

A user's passkeys (WebAuthn credentials). See [Passkeys](passkeys.md).

| Column | Type | Notes |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; index `ix_idt012_user_id`; its bytes are the user handle |
| `credential_id` | bytea NOT NULL | unique `uq_idt012_credential_id` |
| `public_key` | bytea NOT NULL | COSE key |
| `sign_count` | bigint NOT NULL | |
| `aaguid` | uuid NULL | the kind of authenticator, when it says |
| `transports` | varchar(100) NULL | comma-separated (`internal,hybrid`) |
| `backup_eligible` | boolean NOT NULL | |
| `backed_up` | boolean NOT NULL | synced passkey |
| `name` | varchar(100) NOT NULL | the user's label |
| `created_at` | timestamptz NOT NULL | |
| `last_used_at` | timestamptz NULL | |
