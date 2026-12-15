# Passkeys

[← Back to index](../README.md) · Related: [Authentication](authentication.md), [MFA](mfa.md), [Data Model](data-model.md#idt012_passkey), [Spec](../../../projects/2026-12-15-passkeys/spec.md)

---

A **passkey** signs the user in with a key pair kept by their device or password manager (iCloud Keychain,
Google Password Manager, Windows Hello, Bitwarden). Pandora keeps only the public key. The WebAuthn checks and
the ceremony rules live in Tars (`Pottmayer.Tars.Security.Passkeys`, engine `Passkeys.Fido2`); Identity stores
the credentials in `idt012` and turns a verified passkey into tokens.

## 1. Rules

- **Discoverable, with user verification, no attestation.** A sign-in names no user: the passkey says who it is,
  through the user handle, which is the user id's 16 bytes.
- **Two factors in one.** The device and its biometric or PIN: a passkey sign-in never asks for the TOTP code.
- **Adding and removing ask the password again**, and each sends a security e-mail (`PasskeyAdded`,
  `PasskeyRemoved` → Channels `passkey-added`, `passkey-removed`).
- **Refusals read the same.** An unknown passkey, another user's, a bad signature or a used ceremony all answer
  401 `Identity.InvalidCredentials`. After the passkey, the account checks are the password sign-in's
  (`AccountNotActive`, `PendingApproval`).
- A ceremony is single-use and lasts 5 minutes. Ceremonies live in memory: a restart only means trying again.
- The signature counter must go up (synced passkeys always send 0, which passes).

## 2. Flows

```
Add (session)                                    Sign in (anonymous)
POST /passkeys/registration/options {password}   POST /auth/passkey/options
  → { ceremonyId, options }                        → { ceremonyId, options }
browser: navigator.credentials.create            browser: navigator.credentials.get
POST /passkeys/registration                      POST /auth/passkey { ceremonyId, response }
  { ceremonyId, response, name } → passkey         → tokens (as /auth/signin)
```

`options` is the WebAuthn Level 3 JSON (`PublicKeyCredential.parse…OptionsFromJSON`); `response` is the
browser's `credential.toJSON()`.

## 3. Configuration

`Pandora:Identity:Passkeys` (`RpId`, `RpName`, `Origins`, validated at startup). A passkey works only on the host
it was made for:

| Environment | RP ID | Origin |
|---|---|---|
| Local | `localhost` | `http://localhost:5173` (`appsettings.Development.json`) |
| Docker | `PASSKEYS_RP_ID` (default `localhost`) | `APP_BASE_URL` (default `http://localhost:${HTTP_PORT}`) |

In prod, set both to the Tailscale address: passkeys made there don't work on `localhost:8730`, and the reverse.
