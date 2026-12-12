# Whiteboards: database tables

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** built (2026-12-11), T1–T5 on `feat/whiteboards-rebuild`. Spec: [spec.md](spec.md).

Database modeling on a board: a `dbtable` item with one row per column (PK, FK, UK, NOT NULL, identity, default,
check, comment), table-level unique keys, checks and indexes, and relationships drawn from column to column with
crow's foot ends and identifying lines worked out from the columns. Each board picks a dialect (PostgreSQL, MySQL,
SQL Server, Oracle, SQLite) for its list of types. Inspired by what dedicated modeling tools offer, drawn our own
way; no SQL is generated.

## Decisions (2026-12-11)

| # | Decision | Chosen |
|---|---|---|
| D1 | Where details are edited | **Panel + canvas:** name and type on the board, the rest in a side panel. |
| D2 | What a relationship links | **Column to column**, ends and line style worked out from the columns. |
| D3 | Drawing a relationship | **Creates the FK** columns in the child from the parent's PK, or uses the column it is dropped on. |
| D4 | Column types | **A dialect per board**, whose types the type field suggests. |
| D5 | The database template (T5) | **Pack templates in the gallery:** packs can hold templates (`kind: template`, a whole document as `data`); the new-board gallery lists them beside the user's, and `POST boards` takes `packTemplate` (`er.database-model`). |

## As built

- The selection bar adds a column or removes the last one; per-column flags, moving and removing any column are in
  the panel (the spec put toggles on the bar too).
- Columns move with up/down buttons, not by dragging. The header color stays on the selection bar.
- Changing the board's dialect is not an undo step.
- Tables never rotate, so references can anchor on a column's row.

## Steps

| Step | What |
|---|---|
| T1 | Backend: the `dbtable` type, `reference` on connectors, `board.dialect`; tests; MCP guide. |
| T2 | Canvas: the table drawn and edited on the board (name, columns, badges, add/remove/move rows). |
| T3 | Panel: table, columns, keys, checks, indexes and the board's dialect. |
| T4 | Relationships: column anchors, drawing child → parent creates the FK, worked-out ends, the reference's panel. |
| T5 | A database template, the stable docs and the browser check. |
