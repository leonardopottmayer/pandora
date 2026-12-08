# ADR 0005 — Rank, sprints and what J4 leaves out

- **Status:** accepted (J4, 2026-12-07)
- **Rank:** a fractional string over `0-9a-z`, compared ordinally (`COLLATE "C"` in the database). Reordering
  changes one row and writes no history and no version (order is not a field of the item). Existing items were
  backfilled with their zero-padded number, so the old order is kept. The rank stays inside Projects: its second
  use (board columns) is in the same module, so there is no case for tars yet.
- **Sprints are iterations with dates.** The iteration tree holds both; one with a start and an end is a sprint.
  Several sprints may be active or overlap — nothing in the single-user case needs the rule. A closed sprint stays
  closed, and items cannot be put in it.
- **One sprint board per project**, on the requirement level, built on the J3 engine with its own columns. It
  shows the items of the sprint passed in the request, so each sprint does not need its own board.
- **Capacity** counts weekdays only, minus the sprint's team days off and each member's own days off. Planned work
  is the remaining work of the sprint's open items; story points are shown as a total.
- **Closing a sprint** moves every item not in a completed or removed state to the chosen iteration or to the
  backlog, each with a history entry.
- **Left out:** areas and releases (no step reads them yet; they come with the queries and bulk edit of J5), the
  backlog as a tree, bulk actions (J5) and forecasting.
