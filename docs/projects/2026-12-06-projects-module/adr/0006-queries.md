# ADR 0006 — Queries run in memory, by names, with OData left to its own project

- **Status:** accepted (J5, 2026-12-07)
- **Context:** §8.3 asks for one query language used by the screen, the text box, the API, MCP and OData, plus
  saved queries, board filters and style rules.
- **Decisions:**
  - **One tree, one parser, one formatter, all in the backend.** The screen's builder edits the tree; the text box
    goes through `query/parse` and `query/format`, so there is a single grammar to keep right.
  - **Values by name** for types, states, iterations, areas and releases (`type = Bug`, `iteration = 2026 › Q4 ›
    Sprint 23`), as WIQL does: a query reads the same as text and as JSON, and a state name matches that state in
    every type. Custom fields go by id in the tree (their names are free text) and by name in the text. Renaming a
    type or a state changes what a saved query matches.
  - **Evaluated in memory** over the project's items, with history loaded only for `was-ever` / `changed-since`.
    A single user's project stays small; results are capped at 1000 rows. Translating the tree to SQL is the
    upgrade if a project grows past a few tens of thousands of items.
  - **Board filters and style rules are query trees** stored on the board (deferred from J3, ADR 0004).
  - **Bulk edit is all or nothing** and reuses the single-item rules; each changed item gets its own history entry.
  - **Areas and releases** arrive here (deferred from J4, ADR 0005) because queries and bulk edit are their first
    readers.
  - **OData is not in J5.** The spec lets it ship with the OData project, which first builds the shared tars
    package and the API-key access every module will use; Projects' sets join it there.
- **Tars:** the query tree is the second candidate (with Databases); it stays in Projects until Databases is built,
  like the field engine (ADR 0001).
