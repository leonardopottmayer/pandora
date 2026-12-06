# Devices

[← Back to index](../README.md) · Related: [API Keys](api-keys.md), [Authentication](authentication.md), [Data Model](data-model.md#idt009_device), [Pandora Desktop](../../../architecture/en/desktop-client.md)

---

A **device** is a paired computer — Pandora Desktop today; a headless agent or a phone later — that
calls the API with **its own key** instead of the user's session. Background work (the Files agent
scanning a disk with the window closed) cannot ride on a session: sessions expire, and they carry the
user's whole reach.

A device's key is an ordinary [API key](api-keys.md) of kind `desktop`: it lives in `idt010`, has a
list of permissions bounded by its owner's, logs its requests and is revoked with the device. The
device row (`idt009`) keeps what describes the machine.

## 1. Pairing

The user is signed in; the device is paired from the web, with the session:

```
POST /identity/devices  { name, platform, form }
→ { device, key }        ← the key appears here once, never again
```

- `platform`: `windows` | `linux` | `macos` | `android` | `ios`. `form`: `desktop` | `headless` | `mobile`.
- The key is created with `access = listed` and the permissions the Files agent's commands need:
  `files.roots.read`, `files.scans.run`. Like any key, it never does more than its owner may.

Inside Pandora Desktop, **Account → API keys** shows "Connect this computer": the page registers the
device with the computer's name and hands the key to the app through the bridge
(`desktop.storeCredential`), which encrypts it with DPAPI. See
[desktop-client §4.5](../../../architecture/en/desktop-client.md#45-device-credential-phase-d2-needed-by-files).

## 2. Authenticating with a key

The device sends `X-Api-Key: pdk_…`, like any API key (see [API Keys §5](api-keys.md#5-authorization)).
On top of the key's claims, a device's key carries `device_id`.

## 3. Endpoints that need a device

A key reaches every endpoint its permissions allow. An endpoint that only makes sense for a computer
(the Files agent's config is per device) also asks for the device policy:

```csharp
[Authorize(AuthenticationSchemes = DeviceAuthorization.Scheme, Policy = DeviceAuthorization.Policy)]
```

It requires the `device_id` claim, so a session or a key that is not a device's never satisfies it.

## 4. Listing and revoking

`GET /identity/devices` lists the user's **active** devices (newest first); `scopes` and `lastSeenAt`
come from the device's key (its permissions and last use). `DELETE /identity/devices/{id}` revokes the
device **and** its key; revoking the key from the keys screen revokes the device too. Revoked devices
leave the list; their rows stay. Another user's device answers 404. Pairing, listing and revoking are
session-only.

Pandora Desktop checks its key at startup (`GET /identity/devices/me`) and forgets it on a 401, so a
computer revoked from elsewhere shows as "not connected" the next time it opens.
