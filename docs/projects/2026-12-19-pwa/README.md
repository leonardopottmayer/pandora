# Installed app (PWA)

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** P1 built, not yet checked on an iPhone. Started 2026-12-19.

## Goal

Pandora on the phone feels like an app, not a website: installed on the home screen, no zoom when a
field is tapped, a bottom bar for the screens used every day, and a prompt when a release arrives.

## Decisions

- **A PWA first** (P-D1). No Apple developer account or Mac is needed, and it improves the web too. A
  native shell (Capacitor) or a React Native app stays possible later; these fixes carry over.
- **Fields at 16px on touch screens**, in CSS (P-D2). `maximum-scale=1` also stops the zoom, but on
  Android it blocks pinch zoom too.
- **A bottom bar with shortcuts the user picks**, up to four, plus "More" (P-D3), stored in
  `idt003.mobile_shortcuts`. Defaults: Home, Transactions, Agenda today, Notes.
- **A hand-written service worker** (P-D4): network-first page, cached hashed assets, never the API; a
  new worker per release and a reload prompt. `vite-plugin-pwa` was left out: a large dependency that
  precaches screens that may never open.
- **Web push later** (P-D5), as a `web-push` channel in Channels (VAPID, subscriptions per device). It
  needs iOS 16.4+ and the app on the home screen. Not built.
- **Back closes the "More" drawer: not built** (P-D6). It would mean extra history entries next to the
  router's own; iOS standalone has no back button, and Android's back goes to the previous screen.

## Steps

| Step | What | State |
|---|---|---|
| P1 | Viewport, safe areas, theme color, no tap or field zoom, bottom bar + shortcuts (Identity), service worker, reload on a missing chunk, docs | built |
| P2 | Web push through Channels | proposed |

## Stable docs changed

- [Frontend architecture](../../architecture/en/frontend.md): installed app.
- [Frontend design](../../../client-web/DESIGN.md): small screens.
- Identity [preferences](../../modules/identity/en/preferences.md),
  [data model](../../modules/identity/en/data-model.md), [API](../../modules/identity/en/api-reference.md).
