# Library

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** L1, L2 and L3 done; L4 postponed (2026-12-16). Started 2026-12-15.

## Goal

One library for every file Pandora keeps, in the Files module next to the catalog. Folders, rename,
tags, search and download in one place; Notes, Finances, Projects and Whiteboards keep only a reference
to a library file instead of storing it themselves. Later, the Pandora Desktop keeps a copy of chosen
folders on a disk.

## Decisions

- The library lives **inside Files**, next to the catalog (D1, chosen by the user).
- D2–D8 (see the [spec](spec.md#2-decisions)): always on, unlink without deleting,
  no delete while in use, a folder per module, same ids, SQL migrations, tags now.

## Steps

| Step | What | State |
|---|---|---|
| L1 | Library in Files: tables, port, usages, API, tags, page, tools | done |
| L2 | Notes media moves in (same ids) | done |
| L3 | Finances, Projects and Whiteboards move in, with the picker | done |
| L4 | Desktop copy of chosen folders to a disk | postponed |
