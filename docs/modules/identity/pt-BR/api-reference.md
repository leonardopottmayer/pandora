# Referência de API

[← Voltar ao índice](README.md) · Relacionados: [Autenticação](authentication.md), [MFA](mfa.md)

Caminho base: **`/api/v{version}/identity`**. Pontos de entrada de auth são **anônimos**; conta,
preferências e gestão de MFA exigem um access token válido. Erros vêm de falhas tipadas `Result`, com
mensagens **uniformes** onde a existência da conta não pode vazar. **usuário** = sessão ou
[chave de API](api-keys.md) (`X-Api-Key`); **sessão** = só o access token, uma chave recebe 401.

---

## Auth — `/identity/auth`

| Método | Caminho | Auth | Propósito |
|---|---|---|---|
| POST | `/auth/signup` | anon | Cria uma conta (não confirmada); publica `AccountActivationRequested`. |
| POST | `/auth/signin` | anon | Verifica a senha; emite tokens, **ou** um challenge MFA se o MFA está ligado. |
| POST | `/auth/activate` | anon | Consome o token de ativação; confirma o e-mail. |
| POST | `/auth/password/forgot` | anon | Publica `PasswordResetRequested` (resposta uniforme). |
| POST | `/auth/password/reset` | anon | Consome o token de reset; define uma nova senha. |
| POST | `/auth/password/change` | sessão | Troca a senha (verifica a atual). |
| POST | `/auth/refresh` | anon | Rotaciona: consome o refresh token, emite um novo par access + refresh. |
| POST | `/auth/signout` | sessão | Consome o refresh token atual. |
| POST | `/auth/passkey/options` | anon | Inicia um login com passkey → `{ ceremonyId, options }`. |
| POST | `/auth/passkey` | anon | `{ ceremonyId, response }` → tokens, nunca um desafio de MFA. Toda recusa é 401 `Identity.InvalidCredentials`. |

## Usuário atual — `/identity`

| Método | Caminho | Auth | Propósito |
|---|---|---|---|
| GET | `/me` | usuário | O perfil do usuário logado. |

## MFA — `/identity/mfa`

| Método | Caminho | Auth | Propósito |
|---|---|---|---|
| GET | `/mfa/status` | sessão | O MFA está ligado, mais a contagem de códigos de recuperação não usados. |
| POST | `/mfa/setup` | sessão | Gera + guarda (encriptado) um segredo TOTP; devolve dados de provisionamento. |
| POST | `/mfa/enable` | sessão | Confirma um código TOTP; liga o MFA; devolve códigos de recuperação uma vez; publica `MfaEnabled`. |
| POST | `/mfa/disable` | sessão | Desliga o MFA (re-verificando um fator); publica `MfaDisabled`. |
| POST | `/mfa/recovery-codes` | sessão | Regenera os códigos de recuperação. |
| POST | `/mfa/challenge` | anon | Troca um challenge MFA de login + código TOTP/recuperação por tokens. |

## Preferências — `/identity/preferences`

| Método | Caminho | Auth | Propósito |
|---|---|---|---|
| GET | `/preferences` | usuário | Lê as preferências do usuário. |
| PUT | `/preferences` | usuário | Upsert de tema / idioma / fuso / início da semana / tema de cores / cor de destaque / atalhos do celular. |

## Dispositivos — `/identity/devices`

Ver [Dispositivos](devices.md). `dispositivo` = o `X-Api-Key` de um dispositivo pareado; uma sessão nunca o satisfaz. Parear, listar e revogar são só com sessão.

| Método | Caminho | Auth | Propósito |
|---|---|---|---|
| GET | `/devices` | sessão | Os dispositivos ativos do usuário, mais novos primeiro. |
| POST | `/devices` | sessão | Pareia um dispositivo `{ name, platform, form }` → `{ device, key }` (a chave, uma vez: uma chave de API `desktop`). |
| DELETE | `/devices/{id}` | sessão | Revoga; a chave falha a partir da próxima requisição. 404 para dispositivo de outro usuário. |
| GET | `/devices/me` | dispositivo | O próprio dispositivo que está chamando. |

## Chaves de API — `/identity/api-keys`

Ver [Chaves de API](api-keys.md). Só com sessão: uma chave recebe 401 aqui.

| Método | Caminho | Auth | Finalidade |
|---|---|---|---|
| GET | `/api-keys` | sessão | As chaves ativas do usuário (incluindo as de dispositivos), mais novas primeiro. |
| POST | `/api-keys` | sessão | `{ name, kind, access, permissions[], expiresAt? }` → `{ key, secret }` (o segredo, uma vez). `kind`: `agent` \| `integration`; `access`: `full` \| `listed`. 422 `Identity.ApiKeyPermissionNotHeld` para permissão que o usuário não tem. |
| PATCH | `/api-keys/{id}` | sessão | `{ name, access, permissions[], expiresAt? }`. |
| POST | `/api-keys/{id}/rotate` | sessão | Segredo novo → `{ key, secret }`; o antigo falha na hora. |
| DELETE | `/api-keys/{id}` | sessão | Revoga (a chave de um dispositivo revoga o dispositivo também). |
| GET | `/api-keys/{id}/requests?status&before&limit` | sessão | Histórico de uso, mais novo primeiro; `status` = `errors` \| `denied`; `before` = cursor. |

---

## Passkeys — `/identity/passkeys`

Ver [Passkeys](passkeys.md). Só com sessão.

| Método | Caminho | Auth | Função |
|---|---|---|---|
| GET | `/passkeys` | sessão | As passkeys do usuário: `id, name, backedUp, createdAt, lastUsedAt`. |
| POST | `/passkeys/registration/options` | sessão | `{ password }` → `{ ceremonyId, options }`. |
| POST | `/passkeys/registration` | sessão | `{ ceremonyId, response, name }` → a passkey; publica `PasskeyAdded`. 409 `Tars.Passkey.CredentialExists` se já estiver guardada. |
| PATCH | `/passkeys/{id}` | sessão | Renomeia `{ name }`. |
| DELETE | `/passkeys/{id}` | sessão | `{ password }` no corpo; remove; publica `PasskeyRemoved`. |

---

## Contratos (eventos in-process)

Publicados para o [Channels](../../channels/pt-BR/overview.md) transformar em e-mail:

`AccountActivationRequested`, `AccountActivated`, `PasswordResetRequested`, `PasswordChanged`,
`MfaEnabled`, `MfaDisabled`, `PasskeyAdded`, `PasskeyRemoved`.
