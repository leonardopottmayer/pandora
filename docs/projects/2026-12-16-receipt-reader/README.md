# Receipt reader

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** in review (PR into dev). Started 2026-12-16.

## Goal

A photo or PDF of a receipt becomes an expense in the Finances inbox, read by AI, with the receipt
already attached. Off by default: the file goes to the user's AI provider (Gemini) only when the user
turns automatic reading on, or clicks "Read with AI" on one file.

## Decisions

- Automatic reading only with a user setting, **off by default**; a manual button works either way (D1).
- The card comes from the receipt's last four digits; no match leaves the target empty (D2).
- Possible duplicates are marked, using the inbox's existing warning (D3).
- D4–D6 (see the [spec](spec.md#2-decisions)): preferences in Finances, `manual` source, failures keep
  the file in the queue.

## Steps

| Step | What | State |
|---|---|---|
| R1 | Backend: preferences, AI reading, pending expense with the receipt, duplicates, tools, tests | done |
| R2 | Frontend: settings switch, "Read with AI", target picker, duplicate warning; stable docs | done |
