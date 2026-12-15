# Passkeys: spec

[Summary](README.md)

> Designed on 2026-12-15. Steps K1–K4 (§8).
>
> Related: [Identity](../../modules/identity/README.md) ([authentication](../../modules/identity/en/authentication.md),
> [MFA](../../modules/identity/en/mfa.md)) · Tars [ROADMAP](https://github.com/leonardopottmayer/tars/blob/main/ROADMAP.md)
> ("Passkeys (WebAuthn Level 3, FIDO2)", planned) · [Channels](../../modules/channels/README.md) (security e-mails)

---

## 1. What it does

A **passkey** is a key pair kept by the user's device or password manager (iCloud Keychain, Google
Password Manager, Windows Hello, Bitwarden). Pandora keeps only the public key. To sign in, the browser
asks the device to sign a one-time challenge, the device asks for Face ID, a fingerprint or a PIN, and
Pandora checks the signature. No password is typed and nothing a phishing site could reuse ever leaves
the device.

After this work:

- On the sign-in screen the browser (or Bitwarden) **offers the passkey by itself** in the username field,
  and a **"Sign in with a passkey"** button does the same on demand. No username is typed: the passkey
  says who the user is (a *discoverable* credential).
- A passkey sign-in **skips the TOTP step**: the passkey already is two factors (the device and the
  biometric or PIN). Password sign-in keeps TOTP as today.
- The Security page lists the user's passkeys (name, created, last used, synced or not), adds new ones and
  renames or removes them.
- The WebAuthn work lives in **Tars**, for .NET and Node, as an abstractions package plus an adapter over a
  market library, so another library or our own engine can replace it later.

### What it is not

- **Not passwordless accounts.** Sign-up still creates a password; a passkey is added afterwards from the
  Security page. Accounts without a password can come later.
- **No attestation.** Registration asks for `attestation: "none"`: Pandora does not check which brand of
  authenticator made the key. It is the default of the big providers and keeps the user's device private.
- **Not the encryption key** (yet). The WebAuthn PRF extension could later unlock a per-user encryption key;
  that idea is parked.

## 2. Decisions

| | Decision | Chosen |
|---|---|---|
| P1 | Where the WebAuthn code lives | Tars, not Pandora's Identity |
| P2 | Implementations | .NET and Node in the same piece of work |
| P3 | Package shape | Tars pattern: abstractions, the core service, and an adapter per library (Fido2NetLib for .NET, SimpleWebAuthn for Node) |
| P4 | Passkey and TOTP | a passkey sign-in skips TOTP |
| P5 | Sign-in screen | a button and the browser's own suggestion in the username field (conditional UI) |
| P6 | Credential kind | discoverable (`residentKey: "required"`), user verification required, no attestation |
| P7 | Adding or removing a passkey | asks for the current password again, like disabling MFA |
| P8 | Ceremony state in Pandora | the Tars in-memory store: one backend instance, ceremonies live five minutes |
| P9 | Browser side | the browser's own WebAuthn Level 3 JSON methods, no library |

## 3. The two ceremonies

WebAuthn has two exchanges, each in two round trips. Tars calls each exchange a **ceremony** and keeps its
state (the challenge and what the engine needs to check the answer) under a random **ceremony id** until it
is finished or it expires.

```
Registration (signed in)                          Sign-in (anonymous)
 app  → BeginRegistration(user)                   app  → BeginSignIn()
      ← ceremonyId + creation options JSON             ← ceremonyId + request options JSON
 browser: navigator.credentials.create(options)   browser: navigator.credentials.get(options)
 app  → FinishRegistration(ceremonyId, response)  app  → FinishSignIn(ceremonyId, response)
      ← the new credential, stored                     ← user handle + credential id, usage updated
```

Rules every implementation follows:

1. A ceremony is **single-use** and **expires** (default five minutes). Finishing consumes it, whether the
   check passes or not.
2. **User verification is required** (`userVerification: "required"`): a passkey that did not ask for the
   biometric or PIN is refused.
3. The response's `origin` must be one of the configured origins and its `rpIdHash` must match the
   configured **RP ID**.
4. Registration sends the user's existing credential ids in `excludeCredentials`, so one device does not
   register twice.
5. A credential id is unique across all users.
6. **Signature counter:** when the stored counter or the new one is above zero, the new one must be greater;
   otherwise the sign-in is refused as a possible cloned key. Synced passkeys (Apple, Google) always send
   zero, so zero after zero is accepted.
7. The **user handle** (`user.id` in WebAuthn) is opaque bytes chosen by the application, never an e-mail or
   a name. Pandora uses the 16 bytes of the user's id.

## 4. Tars

### 4.1 .NET packages

| Package | Holds |
|---|---|
| `Pottmayer.Tars.Security.Passkeys.Abstractions` | `IPasskeyService` (what the app calls), `IPasskeyEngine` (the seam an adapter implements), `IPasskeyCredentialStore` and `IPasskeyCeremonyStore` (what the app implements or takes from Tars), the records and the error codes |
| `Pottmayer.Tars.Security.Passkeys` | `PasskeyService` (the rules of §3 that are not the engine's: ceremonies, counter, uniqueness, usage), `PasskeysOptions`, the in-memory ceremony store, DI |
| `Pottmayer.Tars.Security.Passkeys.Fido2` | `Fido2PasskeyEngine` over [Fido2NetLib](https://github.com/passwordless-lib/fido2-net-lib) (FIDO-certified) |

The engine only does the WebAuthn checks (origin, RP ID, challenge, type, user verification, signature);
everything else is in the service, so a new engine (another library or our own) only writes four methods.
Options travel as the WebAuthn Level 3 JSON, which every engine reads the same way:

```csharp
public interface IPasskeyEngine
{
    string CreateRegistrationOptions(PasskeyUser user, IReadOnlyList<byte[]> excludeCredentialIds);
    Task<PasskeyRegistration> VerifyRegistrationAsync(string optionsJson, string responseJson, CancellationToken ct);
    string CreateSignInOptions();
    Task<PasskeyAssertion> VerifySignInAsync(string optionsJson, string responseJson, StoredPasskey credential, CancellationToken ct);
}
```

- The ceremony store keeps a `PasskeyChallenge`: the kind (registration or sign-in), the options JSON sent to
  the browser and, for a registration, the user handle.
- `PasskeyRegistration`: credential id, COSE public key, counter, transports, AAGUID, backup eligible,
  backed up.
- `PasskeyAssertion`: credential id, user handle, new counter, backed up.
- The engine throws `PasskeyVerificationException`; the service turns it into `Tars.Passkey.VerificationFailed`.

`IPasskeyService` is what an application calls:

```csharp
Task<PasskeyCeremony> BeginRegistrationAsync(PasskeyUser user, CancellationToken ct);
Task<Result<StoredPasskey>> FinishRegistrationAsync(string ceremonyId, string responseJson, string name, CancellationToken ct);
Task<PasskeyCeremony> BeginSignInAsync(CancellationToken ct);
Task<Result<PasskeySignIn>> FinishSignInAsync(string ceremonyId, string responseJson, CancellationToken ct);
```

`PasskeyUser` is the user handle, a name and a display name. `PasskeySignIn` is the user handle and the
credential id; turning it into tokens is the application's job (it knows whether the account is active,
approved, and so on).

Stores, implemented by the application:

```csharp
public interface IPasskeyCredentialStore
{
    Task<StoredPasskey?> FindAsync(byte[] credentialId, CancellationToken ct);
    Task<IReadOnlyList<StoredPasskey>> ListAsync(byte[] userHandle, CancellationToken ct);
    Task AddAsync(StoredPasskey passkey, CancellationToken ct);
    Task RecordUseAsync(byte[] credentialId, uint signCount, bool backedUp, DateTimeOffset usedAt, CancellationToken ct);
}

public interface IPasskeyCeremonyStore   // Tars ships an in-memory one
{
    Task StoreAsync(string ceremonyId, PasskeyChallenge challenge, DateTimeOffset expiresAt, CancellationToken ct);
    Task<PasskeyChallenge?> ConsumeAsync(string ceremonyId, CancellationToken ct);
}
```

`PasskeysOptions` (in the abstractions, so engines read it), section `Tars:Security:Passkeys`, validated at startup:

| Option | Default | |
|---|---|---|
| `RpId` | required | the domain the passkeys belong to (`localhost`, `pandora.example`) |
| `RpName` | required | the name the device shows |
| `Origins` | required, at least one | full origins accepted in responses (`https://host:port`) |
| `CeremonyLifetime` | 5 minutes | |
| `Timeout` | 60 seconds | sent to the browser |

DI follows the Tars rule of one method per piece: `AddTarsPasskeys()`, `AddTarsPasskeysInMemoryCeremonyStore()`,
`AddTarsPasskeysFido2()`; the application registers its credential store.

Errors (Problem Details, `Tars.` area as spec D1 says): `Tars.Passkey.CeremonyNotFound` (unknown, used or
expired ceremony), `Tars.Passkey.VerificationFailed` (signature, origin, RP ID, user verification, counter),
`Tars.Passkey.UnknownCredential`, `Tars.Passkey.CredentialExists`.

### 4.2 Node packages

The same shape, in the Node naming:

| Package | Holds |
|---|---|
| `@leonardopottmayer/tars-passkeys` | `PasskeyService`, the engine, store and option types, the in-memory ceremony store |
| `@leonardopottmayer/tars-passkeys-simplewebauthn` | the engine over [`@simplewebauthn/server`](https://simplewebauthn.dev) |

Names follow the language (`beginRegistration`, `finishSignIn`); the behavior and the errors are the same as
.NET's.

### 4.3 Spec and conformance

The browser exchange is the WebAuthn Level 3 JSON form (`PublicKeyCredentialCreationOptionsJSON`,
`RegistrationResponseJSON`, base64url binaries), so one frontend works with either backend. A new contract
`spec/passkeys.md` (v1, draft) fixes the parts Tars chooses (§3 rules 1–7, the error codes) and
`spec/conformance/passkeys.json` holds recorded ceremonies: a registration and a sign-in made with a fixed
challenge, RP ID and origin, which both implementations must accept, and tampered copies (another origin,
another RP ID, user verification off, a lower counter, a wrong signature) which both must refuse.
`spec/tokens.md` already reserves `amr: hwk` for a passkey sign-in.

### 4.4 Docs and release

- .NET: `dotnet/docs/security/passkeys.md` (overview, configuration, a scenario), the CHANGELOG.
- Node: the two package READMEs, the CHANGELOG.
- ROADMAP: passkeys move from planned to in.
- Releases: a minor on each side (`dotnet-v0.x`, `node-v0.x`), as `0.x` releases a minor for new packages.

The work happens in a git worktree of the tars repository: another session is working in its main checkout.

## 5. Pandora backend

### 5.1 Data

New table **`idt012_passkey`**:

| Column | Type | |
|---|---|---|
| `id` | uuid PK | |
| `user_id` | uuid NOT NULL | FK → `idt001` `ON DELETE CASCADE`; index |
| `credential_id` | bytea NOT NULL | **unique** (`uq_idt012_credential_id`) |
| `public_key` | bytea NOT NULL | COSE key |
| `sign_count` | bigint NOT NULL | |
| `aaguid` | uuid NULL | which kind of authenticator, when it says |
| `transports` | varchar(100) NULL | comma-separated (`internal,hybrid`) |
| `backup_eligible` | boolean NOT NULL | |
| `backed_up` | boolean NOT NULL | synced passkey |
| `name` | varchar(100) NOT NULL | the user's label ("iPhone", "Bitwarden") |
| `last_used_at` | timestamptz NULL | |
| `created_at` | timestamptz NOT NULL | no audit columns, like `idt009` and the MFA tables |

`IPasskeyCredentialStore` is implemented in Identity's persistence over this table; the user handle maps to
`user_id` (its 16 bytes). Ceremonies use the Tars in-memory store (P8): a restart drops open ceremonies,
which only means trying again. The in-memory store drops expired ceremonies as it goes, since the sign-in page opens one on every visit.

### 5.2 API

| Method | Route | Auth | Does |
|---|---|---|---|
| `GET` | `/identity/passkeys` | user | the user's passkeys: id, name, created, last used, backed up |
| `POST` | `/identity/passkeys/registration/options` | user | checks the current password (P7), starts a registration; returns `ceremonyId` and the options |
| `POST` | `/identity/passkeys/registration` | user | `ceremonyId`, the response and a name; stores the passkey; publishes `PasskeyAdded` |
| `PATCH` | `/identity/passkeys/{id}` | user | renames |
| `DELETE` | `/identity/passkeys/{id}` | user | checks the current password; removes; publishes `PasskeyRemoved` |
| `POST` | `/identity/auth/passkey/options` | anonymous | starts a sign-in; returns `ceremonyId` and the options |
| `POST` | `/identity/auth/passkey` | anonymous | finishes it; returns `TokenDto` like `/auth/signin` |

The passkey sign-in runs the same account checks as the password sign-in after the factor (activated,
approval, the uniform failure that does not say why) and stamps `last_sign_in_at`, but it never issues an MFA
challenge (P4). Rate limiting follows the sign-in endpoints.

### 5.3 Events

`PasskeyAdded` and `PasskeyRemoved` (user id, passkey name, when), published through the outbox. Channels
sends a security e-mail for each, as it does for `MfaEnabled`: a passkey added silently by someone holding a
session becomes visible.

### 5.4 Configuration

`Pandora:Identity:Passkeys` binds the Tars options. The RP ID is the host the browser uses, and a passkey only
works on that host:

| Environment | RP ID | Origins |
|---|---|---|
| Local | `localhost` | `http://localhost:5173` |
| Staging | `localhost` | `http://localhost:8731` |
| Prod | the Tailscale host | `https://<tailscale host>` |

Prod reached as `localhost:8730` cannot use the prod passkeys; the Tailscale address is the one to use, on the
computer and the phone.

### 5.5 What stays out

No MCP tools (credentials are not agent work) and no Assistant actions. The desktop shell (WebView2) is not
checked in this work.

## 6. Pandora frontend

**Sign-in page.**

- The username field gets `autoComplete="username webauthn"`. On mount the page starts a sign-in ceremony and
  calls `navigator.credentials.get({ mediation: "conditional", publicKey })`, so the browser or Bitwarden
  lists the passkey among the suggestions. Picking it signs in.
- A **"Sign in with a passkey"** button below the form aborts the pending conditional call and starts a normal
  one (the device's own sheet).
- Options and responses go through the browser's `PublicKeyCredential.parseCreationOptionsFromJSON`,
  `parseRequestOptionsFromJSON` and `toJSON()` (P9). A browser without them, or without conditional UI,
  shows no button and no suggestion; the password sign-in is untouched.
- Cancelling the device sheet does nothing; a refused passkey shows the uniform sign-in error.
- A conditional ceremony left open past its lifetime is started again, so a page left open still works.

**Security page.** A **Passkeys** card next to MFA:

- the list: name, created, last used, a "synced" tag when backed up;
- **Add passkey**: asks the password, runs the browser's create sheet, then asks a name (suggested from the
  device kind when the AAGUID is known, else empty);
- rename and remove from the row menu, remove asking the password.

i18n in pt-BR and en; the screen follows `client-web/DESIGN.md`.

## 7. Tests

- **Tars, both sides:** the conformance vectors (§4.3); the service rules with a fake engine (ceremony single
  use and expiry, counter, duplicate credential, exclude list); options validation.
- **Pandora:** integration tests with a fake `IPasskeyEngine` (the real ceremonies need a device): registration
  asks the password, sign-in returns tokens and skips MFA, an unknown or foreign credential fails uniformly,
  removing needs the password, the events are published. Front: the Security card and the sign-in button with
  a mocked `navigator.credentials`.
- **By hand, in the browser:** add a passkey with Bitwarden and with Windows Hello locally, sign in with each
  through the suggestion and the button; in prod, the iPhone over the Tailscale address.

## 8. Steps

| Step | What |
|---|---|
| K1 | Tars .NET: the three packages, `spec/passkeys.md` and the vectors, tests, docs |
| K2 | Tars Node: the two packages passing the same vectors, docs; both releases |
| K3 | Pandora backend: `idt012`, the store, the endpoints, the events and e-mails, configuration, tests, Identity docs |
| K4 | Pandora frontend: sign-in page and Security card, checked in the browser |

Pandora takes the Tars packages from the releases of K2 (or the local feed while K3 is in progress).
