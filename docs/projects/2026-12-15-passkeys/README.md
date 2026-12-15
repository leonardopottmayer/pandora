# Passkeys

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** K1–K3 built; K4 built, waiting for review. Started 2026-12-15.

## Goal

Sign in to Pandora with a passkey (Face ID, Windows Hello, Bitwarden) instead of the password and the TOTP
code, with the browser or the password manager offering the passkey by itself on the sign-in screen.

## Decisions

- The WebAuthn work lives in **Tars**, for **.NET and Node** together, in the Tars pattern: abstractions, a core
  service and an adapter per library (Fido2NetLib, SimpleWebAuthn), leaving room for our own engine.
- A passkey sign-in **skips TOTP**: the passkey already is two factors.
- The sign-in screen has a **button and the browser's own suggestion** in the username field.
- Discoverable credentials, user verification required, no attestation.
- Adding or removing a passkey asks for the password again; both send a security e-mail.

## Steps

| Step | What | State |
|---|---|---|
| K1 | Tars .NET packages, `spec/passkeys.md` and conformance vectors | built (tars `feat/passkeys`) |
| K2 | Tars Node packages (releases with the user) | built (tars `feat/passkeys`) |
| K3 | Pandora backend: `idt012`, endpoints, events | built |
| K4 | Pandora frontend: sign-in page and Security card | built, waiting for review |
