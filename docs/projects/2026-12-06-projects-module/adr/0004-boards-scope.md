# ADR 0004 — What the J3 boards leave for later

- **Status:** accepted (J3, 2026-12-06)
- **Context:** the spec puts `filter`, `style_rules` and `lane_field` on `prj016_board`, and lists the sprint board
  and in-column ordering with the board engine.
- **Decision:** J3 builds kanban boards only (one automatic board per backlog level, plus extra ones), with a column
  tree, state mapping per type, display-only WIP limits, manual lanes and card fields. It leaves out:
  - **style rules and the board filter** — both are query-tree conditions (§8.3), which arrive with J5; they come as
    new nullable columns then;
  - **lanes from a field** — manual lanes cover the single-user case; `lane_field` comes as a nullable column later;
  - **the sprint board** — it needs iterations (J4);
  - **ordering inside a column** — cards sort by item number until the fractional rank of J4 exists; then dragging
    within a column reorders by rank.
- **Placement is computed, not stored as truth:** `prj020_board_item` only remembers which of several leaves sharing
  a state a card was dropped in, and its lane. When the item's state changes elsewhere (the item form, MCP), the
  card falls back to the first leaf mapped to its new state. Nothing has to be kept in sync on every item update.
- **Default boards are created lazily** too (on first list), so projects created before J3 get theirs without a
  data migration.
- **Removed items do not show** on boards; completed ones do (they sit in the done columns).
- **Consequences:** a board is fully usable for the "Rollout" case of J3; J4 and J5 add to it without changing what
  J3 stores.
