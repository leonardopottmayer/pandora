# Whiteboards 2 W8 — version history: contract

Repo G:\dev\pandora, branch `feat/whiteboards-2`. Project: [README](../README.md), [backlog](../backlog.md). Builds on
W1–W6 (W7 was skipped) and the module as documented in [docs/modules/whiteboards](../../../modules/whiteboards/README.md).
Read CLAUDE.md, docs/architecture/en/coding-standards.md, docs/architecture/en/frontend.md and client-web/DESIGN.md first.

**Done when:** a board keeps earlier states of its document on its own while it is edited, by the user or by an agent;
the user opens the history, looks at any earlier state on the board itself without changing it, names a state, and
restores one, and the restore can itself be undone from the history; agents list, read and restore versions through
MCP; engine and backend tests pass; the budgets are met on the 5,000-item board and the numbers are in the project
README.

**What is there today:** `wbd002_board_content` holds one document per board and a `version` counter that only guards
concurrent saves; the web saves 1.5 s after the last change, so a version per save (as Notes does for pages) would be
hundreds of full documents an hour. Board images are never purged, so an old state still shows its pictures.

## Decisions (confirmed 2026-12-09: A for all)

| # | Question | Options | Recommended |
|---|---|---|---|
| D1 | When a version is kept | **A** checkpoints: a save that comes 10 minutes or more after the newest version first copies the document as it was (before the save) into the history, in the same transaction; an agent's change (any MCP write) always does so first, unless a version was kept in the last minute; a restore does so too. **B** every save, as Notes: complete, but a big board grows by megabytes in minutes of editing. **C** only by hand ("Save version"): small, but a bad change made before anyone thought of it is lost. | **A**: a state at most 10 minutes old is always there, an agent's work can always be taken back, and the cost is one copy inside the database per 10 minutes of work. |
| D2 | How long versions are kept | **A** the 100 newest unnamed versions of a board, plus every named one; the oldest unnamed one goes when a new one comes. **B** forever, as Notes. **C** by age: all of the last day, one per day for a month, one per week after. | **A**: a simple rule with a known ceiling per board; C keeps more of the far past but is harder to explain and to test. |
| D3 | Naming a version | **A** "Save version" in the history panel keeps the current document as a version with a name (up to 80 characters); any version can be named or renamed later; named ones are never pruned. **B** no names: only automatic versions. | **A**: a name is how the user marks "before the redesign"; it also gives C's "by hand" without its gap. |
| D4 | Looking at a version | **A** the history is a side panel (newest first, time, source, name); picking one shows it on the canvas, read-only, with a bar on top ("Version of 9 Dec, 14:32 · Restore · Back to current"); panning, zoom, find and the list work, editing does not. **B** A plus a comparison: items added, removed and changed since that version marked on the canvas. **C** a list and a restore, with no preview. | **A**: seeing the old board is what answers "is this the one?"; a comparison can come later on the same panel. |
| D5 | MCP | **A** `whiteboards_list_versions` (newest first, with source and name) and `whiteboards_restore_version`; `whiteboards_get_board` takes an optional `version` to read an old state. **B** no new tool: history only in the web. | **A**: an agent that made a mess can see it and take it back, which is the main reason for D1's agent checkpoints. |

## Scope of W8

- **Versions are kept on the backend**, on every way the document changes: the web's save, every MCP write
  (`_add_items`, `_update_items`, `_align_items`, `_delete_items`, `_update_board_settings`), a restore. The copy is
  made by the database (`INSERT … SELECT` from `wbd002`) in the save's transaction, so the document does not travel
  twice. A save that does not change the document keeps no version.
- **Source of a version:** `edit` (checkpoint of web edits), `agent` (before an MCP change), `restore` (before a
  restore, with the number restored), `named` (kept by "Save version").
- **History panel:** a clock button in the board's toolbar opens it; pending saves finish first, as in Notes. Each
  row: time (relative today, the date before), source as an icon and a word, name if any, a menu to name, rename or
  restore. Versions within the same hour of the same source are grouped for display only.
- **Preview:** the version is loaded into a second, read-only engine over the same canvas area; the live board is not
  touched and keeps its unsaved changes. Its images come from the board's image store as usual.
- **Restore:** keeps the current document as a `restore` version, then saves the chosen one as the board's document
  (a new `version` counter value, like any save); the open editor reloads it; undo does not cross a restore (the undo
  stack is cleared), the history does it.
- Deleting a board deletes its versions; archiving keeps them. Exporting a board (W5) exports the current document
  only.
- Not in W8: comparing versions, restoring a single item or frame from an old version, branches, versions of the
  board's name or settings outside the document, a version per save.

## Data

- New table `wbd005_board_version`: `id` (uuid v7), `board_id` (FK to `wbd001`, cascade on delete), `number` (bigint,
  per board, from 1), `created_at`, `source` (`edit`, `agent`, `restore`, `named`), `restored_from` (bigint, null),
  `name` (varchar 80, null), `item_count` (int), `document` (jsonb). Unique `(board_id, number)`; index on
  `(board_id, created_at desc)`. A new migration; no existing migration is edited. Existing boards start with no
  versions.
- Pruning (D2) runs in the same transaction that keeps a version: unnamed versions past the 100th newest are deleted.

## Backend

- `IBoardContentRepository.ReplaceAsync` gains the checkpoint step (copy, then prune) when the rule of D1 says so;
  the rule itself is a small domain function (time of the newest version, source, now) with its own tests.
- Queries: list versions (summaries without `document`, 100 a page, cursor by number), get one version.
- Commands: name a version, keep the current document as a named version, restore a version (expected board version
  in the request; a conflict is 409, as for saves).
- REST: `GET /api/v1/whiteboards/boards/{id}/versions?before={number}`, `GET …/versions/{number}`,
  `POST …/versions` (save version with a name), `PATCH …/versions/{number}` (name), `POST …/versions/{number}/restore`.
- MCP as in D5. Guide topic `whiteboards`: versions, and that an agent's change can be taken back.

## Frontend

### Engine (`engine/`)

| Where | What |
|---|---|
| `Engine.ts` | A read-only mode: no editing tools, no selection handles, no autosave hooks; find and the list still work. |

### Web (`components/`, `pages/`)

- The history panel (antd `Drawer`, the list pattern of DESIGN.md), the preview bar, the "Save version" and name
  dialogs, the restore confirmation; `BoardPage` swaps the live engine for the preview engine and back.
- Services and query keys for the five routes; i18n en and pt-BR.

## Tests

- Backend unit: the checkpoint rule (window, agent minute, restore, unchanged document), pruning keeps named versions,
  restore keeps the current state first, name length.
- Integration: web saves over time keep versions at the rule's moments; an MCP change keeps a version and
  `_restore_version` takes it back; `_get_board` with `version`; deleting the board removes its versions.
- Engine (Vitest): read-only mode refuses edits and keeps find and the list.

## Budgets

On the 5,000-item bench board: the time of a save that keeps a version against one that does not; the size of one
version in the database (`pg_column_size`); listing versions; opening a version in preview. Numbers in the project
README.

## Docs in W8

- The module docs: overview (history, preview, restore, names), data model (`wbd005`, the checkpoint and pruning
  rules), API reference (routes and MCP tools), implementation status, the guide topic.
- This project's README and backlog: W7 skipped, W8 built, with its measurements.

## Checks before the commit

`dotnet build` and the module's tests, the integration tests of the module, the migration applied on the local
database, `npm run lint`, `npm test` and `npm run build` in client-web; the history checked in the browser (light and
dark).

## Built differently

- **`whiteboards_get_board` takes `historyVersion`**, not `version`: the board it returns already has a `version` (the
  save counter), and one name for two things would mislead an agent.
- **No index on `created_at`:** versions are read by `(board_id, number)`, and the number grows with time, so the
  unique index serves the list and the newest-version check.
- **The history is a side panel** like the list and the layers, not an antd Drawer, so the board stays usable beside it;
  the preview bar is centred in the room the panel leaves.
- **Copying from a version** works through select all (Ctrl A) and the list; the preview refuses every other key that
  would change it.
