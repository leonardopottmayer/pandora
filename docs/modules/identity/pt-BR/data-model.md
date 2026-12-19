# Modelo de dados

[← Voltar ao índice](README.md) · Relacionados: [Arquitetura](architecture.md), [Autenticação](authentication.md)

Schema PostgreSQL **`identity`**. Convenções: PK `uuid DEFAULT uuid_generate_v7()`, timestamps
`TIMESTAMPTZ`, constraints nomeadas, enums como `VARCHAR` + `CHECK`. Segredos nunca são guardados em
texto puro — tokens como **hashes** SHA-256, o segredo MFA **encriptado**.

As migrations ficam em `migrations/migrations/identity/`.

## Catálogo de tabelas

| # | Tabela | Conteúdo |
|---|---|---|
| idt001 | `user` | A conta |
| idt002 | `stored_refresh_token` | Refresh tokens rotativos, uso único |
| idt003 | `user_preferences` | Padrões de UI + agendamento por usuário |
| idt004 | `account_activation_token` | Tokens de ativação por e-mail |
| idt005 | `password_reset_token` | Tokens de reset de senha |
| idt006 | `mfa_credential` | Segredo TOTP encriptado |
| idt007 | `mfa_recovery_code` | Códigos de backup de uso único |
| idt008 | `mfa_challenge` | Tokens de challenge de step-up no login |
| idt009 | `device` | Computadores pareados (cada um aponta para a sua chave) |
| idt010 | `api_key` | Chaves de API: hash, tipo, acesso, permissões, validade |
| idt011 | `api_key_request` | Histórico de cada requisição feita com chave |
| idt012 | `passkey` | Passkeys: id da credencial, chave pública, contador, nome |

---

## idt001_user

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `name` | varchar(150) NOT NULL | |
| `username` | varchar(50) NOT NULL | **único** (`uq_idt001_username`) |
| `email` | varchar(255) NOT NULL | **único** (`uq_idt001_email`) |
| `password_hash` | text NOT NULL | Argon2id |
| `email_confirmed_at` | timestamptz NULL | definido na ativação |
| `disabled_at` | timestamptz NULL | desativação suave |
| `awaiting_approval_since` | timestamptz NULL | ativada com aprovação exigida; limpa ao aprovar |
| `mfa_enabled` | bool DEFAULT false | dirige o challenge de login |
| `last_sign_in_at` / `last_password_changed_at` | timestamptz NULL | |
| `created_by/created_at/updated_by/updated_at` | | auditoria; `created_by`/`updated_by` com FK de volta para `idt001` |

## idt002_stored_refresh_token

Backing store do `IRefreshTokenService` do Tars. O token é guardado **hasheado** e é de uso único.

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `key` | varchar(100) NOT NULL | **único** (`uq_idt002_key`) — o identificador do token |
| `token_hash` | varchar(64) NOT NULL | SHA-256 do token |
| `subject` | varchar(100) NOT NULL | o usuário |
| `claims_json` | text NOT NULL | snapshot de claims re-emitido no refresh |
| `expires_at` | timestamptz NOT NULL | |
| `metadata_json` | text NULL | ex. metadados de dispositivo/agente |
| `consumed_at` | timestamptz NULL | definido na rotação; um token consumido não pode dar refresh de novo |

## idt003_user_preferences

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | **único** (`uq_idt003_user_id`); FK → idt001 `ON DELETE CASCADE` |
| `theme` | varchar(20) NOT NULL | `light \| dark \| system` (`chk_idt003_theme`) |
| `language` | varchar(10) DEFAULT 'en' | `pt-BR \| en` (`chk_idt003_language`) |
| `time_zone` | varchar(64) DEFAULT 'America/Sao_Paulo' | IANA |
| `palette` | varchar(20) DEFAULT 'default' | `default \| claude \| reddit` (`chk_idt003_palette`) |
| `accent_color` | varchar(7) NULL | `#rrggbb`; nulo é a do próprio tema |
| `mobile_shortcuts` | text[] NULL | A barra inferior do celular: chaves de tela do cliente web, em ordem; nulo é o padrão |
| `week_starts_on` | varchar(10) DEFAULT 'sunday' | `sunday…saturday` (`chk_idt003_week_starts_on`) |

## idt004_account_activation_token / idt005_password_reset_token

Mesma forma — um token de uso único, hasheado, com expiração, ligado a um usuário.

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid → idt001 | `ON DELETE CASCADE` |
| `token_hash` | varchar(64) NOT NULL | **único** |
| `expires_at` | timestamptz NOT NULL | |
| `consumed_at` | timestamptz NULL | uso único |

## idt006_mfa_credential

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | **único** (`uq_idt006_user_id`); FK → idt001 `ON DELETE CASCADE` |
| `secret_cipher` | text NOT NULL | o segredo TOTP, **encriptado** |
| `confirmed_at` | timestamptz NULL | definido quando o enrolamento é confirmado |
| `last_used_step` | bigint NULL | o último passo de 30 segundos em que um código foi aceito (sem reuso) |
| `created_at` | timestamptz | |

## idt007_mfa_recovery_code

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; índice `ix_idt007_user_id` |
| `code_hash` | varchar(64) NOT NULL | **único** |
| `consumed_at` | timestamptz NULL | uso único |
| `created_at` | timestamptz | |

## idt008_mfa_challenge

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; índice `ix_idt008_user_id` |
| `token_hash` | varchar(64) NOT NULL | **único** |
| `expires_at` | timestamptz NOT NULL | curta duração |
| `consumed_at` | timestamptz NULL | uso único — trocado pelo access token |

## idt009_device

Um computador pareado; a chave dele fica na idt010 — ver [Dispositivos](devices.md).

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; índice `ix_idt009_user_id` |
| `name` | varchar(100) NOT NULL | ex. o nome do computador |
| `platform` | varchar(20) NOT NULL | `chk_idt009_platform`: `windows` \| `linux` \| `macos` \| `android` \| `ios` |
| `form` | varchar(20) NOT NULL | `chk_idt009_form`: `desktop` \| `headless` \| `mobile` |
| `api_key_id` | uuid NULL | FK → idt010 `ON DELETE CASCADE`; único `uq_idt009_api_key_id`; a chave `desktop` do dispositivo (preenchida em toda linha) |
| `created_at` | timestamptz NOT NULL | |
| `revoked_at` | timestamptz NULL | preenchido ao revogar, junto com o da chave |
| `key_hash`, `scopes`, `last_seen_at` | — | **sem uso** desde a mudança para a idt010 (2026-12-08); `key_hash` passou a aceitar nulo. Removidas uma release depois. |

## idt010_api_key

Uma chave que chama a API em nome do dono — ver [Chaves de API](api-keys.md).

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | dono; FK → idt001 `ON DELETE CASCADE`; índice `ix_idt010_user_id_active` (não revogadas) |
| `name` | varchar(100) NOT NULL | |
| `kind` | varchar(20) NOT NULL | `chk_idt010_kind`: `agent` \| `integration` \| `desktop` \| `app` |
| `key_hash` | varchar(64) NOT NULL | SHA-256 do segredo; **único** |
| `key_hint` | varchar(20) NOT NULL | `pdk_a1B2…x9Yz`; `pdk_…` nas chaves vindas da idt009 |
| `access` | varchar(10) NOT NULL | `chk_idt010_access`: `full` \| `listed` |
| `permissions` | text[] NOT NULL | a lista de uma chave `listed`; vazia na `full`; padrão `{}` |
| `expires_at` | timestamptz NULL | nulo = nunca |
| `last_used_at` | timestamptz NULL | atualizado no máximo a cada 5 min |
| `revoked_at` | timestamptz NULL | a chave para de funcionar |
| `created_at`, `updated_at` | timestamptz NOT NULL | |

## idt011_api_key_request

O histórico de uso: uma linha por requisição feita com chave, mantida para sempre.

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `api_key_id` | uuid NOT NULL | FK → idt010 `ON DELETE CASCADE`; índice `ix_idt011_api_key_id_occurred_at` (`occurred_at DESC`) |
| `user_id` | uuid NOT NULL | o dono, para a visão do admin |
| `method` | varchar(10) NOT NULL | |
| `operation` | varchar(200) NOT NULL | template da rota (`/api/v{version:apiVersion}/goals`) |
| `status` | smallint NOT NULL | |
| `duration_ms` | integer NOT NULL | |
| `ip` | varchar(45) NULL | |
| `user_agent` | varchar(300) NULL | truncado |
| `occurred_at` | timestamptz NOT NULL | |

---

## idt012_passkey

As passkeys do usuário (credenciais WebAuthn). Ver [Passkeys](passkeys.md).

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → idt001 `ON DELETE CASCADE`; index `ix_idt012_user_id`; seus bytes são o user handle |
| `credential_id` | bytea NOT NULL | unique `uq_idt012_credential_id` |
| `public_key` | bytea NOT NULL | COSE key |
| `sign_count` | bigint NOT NULL | |
| `aaguid` | uuid NULL | o tipo de autenticador, quando ele informa |
| `transports` | varchar(100) NULL | separados por vírgula (`internal,hybrid`) |
| `backup_eligible` | boolean NOT NULL | |
| `backed_up` | boolean NOT NULL | passkey sincronizada |
| `name` | varchar(100) NOT NULL | o nome dado pelo usuário |
| `created_at` | timestamptz NOT NULL | |
| `last_used_at` | timestamptz NULL | |
