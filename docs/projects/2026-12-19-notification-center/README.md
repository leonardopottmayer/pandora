# Notification center

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** N1 and N2 built. Started 2026-12-19.

## Goal

A bell in the top bar with the user's notifications, pushed live over Server-Sent Events, and long
processes (an import read by AI) shown as one notification that changes in place while the screen that
started them shows each step. Email and Telegram get the end of a process, with a link.

## Decisions

- "In the app" is a channel of Channels, with the same preferences (N-D1).
- SSE through Tars `Web.Realtime`, read with `fetch` so the token stays in the header (N-D2, N-D3).
- One notification per process, updated in place; only the end goes to email/Telegram (N-D4).
- Modules report progress through `IProcessNotifier`, in-process (N-D5).
- Notifications are kept forever as history; only the latest state of a process is kept (N-D7).

## Steps

| Step | What | State |
|---|---|---|
| N1 | Backend: `app` channel, `chn008`, `IProcessNotifier`, SSE, API, MCP, tests | built |
| N2 | Frontend: bell, history, preferences column, `useProcess`; stable docs | built |
