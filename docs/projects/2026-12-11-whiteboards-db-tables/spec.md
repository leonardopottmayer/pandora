# Whiteboards: database tables — spec

[README](README.md) · [Português](spec.pt-BR.md)

## Goal

Draw a real database model on a board: tables with typed columns and their constraints, and the relationships
between them, readable at a glance and complete enough to hand to someone who writes the DDL. Not in scope: SQL
generation, reading a live database, converting types between dialects, views' columns from a query, triggers,
sequences and stored procedures.

## The table item (`dbtable`)

A boxed item (`x`, `y`, `w`, `h`), never a container. Its height follows its rows (as a grid's does); its width is
the user's.

```json
{
  "type": "dbtable",
  "data": {
    "name": "order",
    "schema": "sales",
    "comment": "One customer order.",
    "columns": [
      { "id": "c1", "name": "id", "type": "bigint", "pk": true, "identity": true },
      { "id": "c2", "name": "customer_id", "type": "bigint", "nn": true },
      { "id": "c3", "name": "code", "type": "varchar(20)", "nn": true, "uk": true },
      { "id": "c4", "name": "total", "type": "numeric(12,2)", "nn": true, "default": "0", "check": "total >= 0" },
      { "id": "c5", "name": "note", "type": "text", "comment": "Free text from the customer." }
    ],
    "uniques": [{ "id": "u1", "name": "uq_order_customer_code", "columns": ["c2", "c3"] }],
    "checks": [{ "id": "k1", "name": "ck_order_total", "expression": "total >= 0" }],
    "indexes": [{ "id": "i1", "name": "ix_order_customer", "columns": ["c2"], "unique": false }],
    "style": { "fill": "blue" }
  }
}
```

- **Column** — `id` (stable, so references survive renames), `name`, `type` (free text, as `varchar(120)`), and the
  flags `pk`, `nn` (NOT NULL; a PK column is always NOT NULL), `uk` (unique on its own), `identity`
  (auto-increment), plus `default`, `check` and `comment` as text. Several `pk` columns make a composite key.
- **FK is never stored on a column**: a column is FK when a reference names it. So a reference removed leaves a
  plain column, and the badge cannot disagree with the lines.
- **Table-level** `uniques` (named keys over several columns), `checks` (named expressions) and `indexes` (named,
  over columns in order, `unique` or not). Names are optional.
- `schema` and `comment` are optional; `style.fill` colors the header.

## Relationships (`reference` on a connector)

A relationship is a connector between two tables whose `data.reference` says which columns refer to which:

```json
{
  "type": "connector",
  "data": {
    "from": { "item": "<child table>", "anchor": "auto" },
    "to": { "item": "<parent table>", "anchor": "auto" },
    "routing": "elbow",
    "reference": {
      "columns": [{ "from": "c2", "to": "p1" }],
      "name": "fk_order_customer",
      "onDelete": "restrict",
      "onUpdate": "no-action"
    }
  }
}
```

- `columns` pairs child columns with parent columns (several for a composite key); the line leaves the first child
  column's row and arrives at the first parent column's row, on the side that faces the other table.
- **Worked out from the columns, never stored:**
  - Parent end: one (`er-one`) when every FK column is NOT NULL, else zero or one (`er-zero-one`).
  - Child end: one (`er-zero-one`) when the FK columns are unique on their own (UK, a unique key or the whole PK),
    else many (`er-zero-many`).
  - Identifying (solid line) when the FK columns are part of the child's PK; non-identifying (dashed) otherwise.
- `onDelete` / `onUpdate`: `no-action` (default), `restrict`, `cascade`, `set-null`, `set-default`. `name` is
  optional.
- Deleting a column drops its pairs; a reference left with no pair goes away. Deleting a table takes its
  references (as any attached connector). Deleting a reference keeps the FK columns, now plain columns.

## The board's dialect

`board.dialect`: `postgresql` (default), `mysql`, `sqlserver`, `oracle`, `sqlite`. It only feeds the type
suggestions (each dialect's usual types, with a parameter placeholder where it takes one, as `varchar(n)`); changing
it never rewrites types. It is set from the table panel and saved with the document.

## On the board (T2)

- Header: the name (`schema.name` when there is a schema) on the header fill; a view of rows under it.
- One row per column: a key badge (gold key for PK, a linked key for FK, both for a PK that is also FK), the name
  (bold when NOT NULL), the type on the right in a muted color, and small flags after it: `UK`, `AI` (identity),
  `CK` (check), `DF` (default). The rows of an FK column take the badge from the references.
- Double click on a name or a type edits it in place (plain text). Enter on the last row adds a column; Tab moves
  name → type → next row's name.
- The selection bar: add column, remove the column under edit, move it up or down, toggle PK, NN and UK, open the
  panel.
- Below a zoom of 0.3 the rows draw as bars, like other text.

## The panel (T3)

Opens on the right when one table (or a reference) is selected, from a bar button or a double click on the header:

- **Table:** name, schema, comment, header color; the board's dialect.
- **Columns:** one row each, draggable to reorder: name, type (an autocomplete of the dialect's types, free text
  allowed), PK, NN, UK, AI checkboxes, default, check and comment; add and remove.
- **Unique keys, checks, indexes:** add, name, pick columns (in order for an index), remove.
- **A reference**, when one is selected: its name, the column pairs (child column → parent column), on delete, on
  update; the worked-out cardinality and identifying shown read-only.

Every change goes through the engine's commands, so undo, autosave and history work as for any edit.

## Drawing relationships (T4)

- With the connector tool (or dragging from a row's edge), a drag from a table to another makes a reference from
  the **child** (where it starts) to the **parent** (where it ends).
- Dropped on a **column** of the parent, that column is the target; dropped on the table, its PK is.
- If the drag started on a **column** of the child, that column is the FK (one pair, to the target). If it started
  on the table, new FK columns are added to the child, one per target column: named `<parent>_<column>`
  (`customer_id`), the same type (an identity's `serial`/`identity` type maps to its plain integer type),
  NOT NULL — all in one undo step.
- A connector between tables made before this (no `reference`) stays a plain connector.

## MCP

No new tool: agents create tables and references with `whiteboards_add_items` / `_update_items` in the format
above, and the guide topic `whiteboards` describes it with an example. The backend checks:

- `dbtable`: name required; columns with unique ids and names, known flags, text fields within limits; uniques,
  checks and indexes naming existing columns.
- `reference`: only on a connector between two `dbtable`s; each pair's columns exist in the right table; known
  actions.
- `board.dialect`: one of the five.

## Steps and acceptance

| Step | Done when |
|---|---|
| T1 | The document takes tables, references and the dialect, and refuses bad ones with a clear error (unit tests); deleting a column through MCP drops its pairs; the guide shows a two-table example. |
| T2 | A table can be placed from the toolbar, renamed, given columns and types on the board, and its badges show PK/FK/UK/NN/AI/CK/DF; it saves and reloads. |
| T3 | Every field of the panel round-trips; uniques, checks and indexes can be made over columns; the dialect changes the suggestions. |
| T4 | Dragging from a child to a parent creates the FK and the line; ends and dashes follow NOT NULL, UK and PK changes live; deleting a column or table cleans the references. |
| T5 | A "Database model" template in a pack, the stable docs updated, and everything checked in the browser. |
