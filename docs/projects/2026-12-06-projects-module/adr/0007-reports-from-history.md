# ADR 0007 — Reports read the item history; dashboards and roadmap in J6

- **Status:** accepted (J6, 2026-12-07)
- **Reports are computed on read from `prj015_item_history`.** No snapshot table and no daily job. Each item's
  timeline is replayed forward from its creation revision (which records every set field); a field that never
  appears in the history takes the item's current value. The value of an item "on day D" is its value after the last
  revision of D. Chosen over a daily snapshot job because it needs no new table, covers every sprint built before J6
  and cannot miss a day when the job does not run. ponytail: every report loads the project's items and their
  history, like the queries of ADR 0006; fine for a single user's projects, add a snapshot table if a report on a
  project with tens of thousands of items gets slow.
- **What the history gives, and how it is read:**
  - The state is recorded by name. A name reads as the category of the state with that name in the item's type on
    that day (the type is also in the history), the same rule `was-ever` on `category` uses. A name no longer found
    counts as `proposed` (open).
  - The iteration is recorded by path and the release by name. An item is in a sprint on day D when its iteration
    path on D equals the sprint's current path. Renaming a sprint, or an iteration above it, loses the days before the
    rename (known gap; renames are rare).
  - `removed` items are left out of every report on the days they are removed.
- **Done means the `completed` category.** `resolved` still counts as open, as on the sprint close of ADR 0005. Cycle
  time starts at the first day in `in-progress` (or `resolved`, when `in-progress` was skipped).
- **Days are the caller's days**, in the effective time zone from Identity (`IEffectiveTimeZoneResolver`). The query
  macro `@today` moves to the same zone, which closes the J5 gap "`@today` uses UTC".
- **Burndown and the ideal line:** the ideal line goes from the scope on the first day to zero on the last, falling
  only on working days (weekdays minus the sprint's team days off, as capacity counts them). The metric is story
  points, remaining work (hours) or item count, chosen per request.
- **Query trend is narrowed.** The spec asks for any saved query "as a trend over time (from the history)". Running a
  whole query against the past would need every query field rebuilt per day. J6 ships the trend as the items the
  query matches today, counted per day by their state category on that day (a cumulative flow scoped by the query).
  The pie, bar, stacked bar and pivot charts run the query as it is now.
- **Cumulative flow is by state category only.** Board column placement is not in the history in a form a report can
  replay; per-column flow is left out.
- **Dashboards are one table** (`prj025_dashboard`) with the widgets in a `jsonb` array: a widget has no life outside
  its dashboard, so a second table buys nothing. Personal or shared, like saved queries. Layout is a 12-column grid
  with explicit positions; editing moves and resizes widgets with controls, not drag and drop (no grid library).
- **Roadmap is read-only in J6:** portfolio items on a timeline from their start and target dates, predecessor links
  as dependencies, releases as markers. Dates are edited in the item drawer; dragging bars is later.
- **Left out:** per-column cumulative flow, a historical query trend, forecasting (Monte Carlo), report export
  (CSV of the numbers is client side, as in J5), drag-to-reschedule on the roadmap.
