# ADR 0003 — Workflow rules: transitions, reasons and removed states

- **Status:** accepted (J2, 2026-12-06)
- **Decisions:**
  - A type with no transitions lets an item move between any of its states; with transitions, a move A→B needs
    A→B. Staying in the same state is always allowed and keeps the item's reason. On create any state is allowed.
  - A transition's reasons are optional. When it lists reasons, the item's reason must be one of them or empty;
    when it lists none, the reason is empty. The reason lives on the item (`prj012.reason`) and in its history.
  - An edit or removal may not empty a category from `proposed` to `completed` that has states (`CategoryRequired`).
    The spec asks for every category from `proposed` to `completed`, but the Basic and Scrum templates have no
    `resolved` state, so the rule only protects the categories a type already uses; adding a state never fails.
  - On create any state is allowed, and a reason, if given, must be a reason of some transition into that state.
  - New types start with New, Active, Resolved and Closed, in the Agile template's colors, and no transitions.
  - Removing a state that holds items requires a target state of the same type; the items move there with a
    history entry and a new version, and lose their reason. The move ignores the transitions (it is an admin action).
  - A type with items cannot be deleted (disable it instead); deleting a type removes it from other types'
    allowed parents.
  - Any level can be renamed; only portfolio levels are added, reordered or removed, so each project keeps one
    requirement and one task level (spec §4.3).
  - Every handler checks all its inputs before changing anything: the unit of work commits even when a handler
    returns a failure.
- **Why:** these follow Azure Boards' behavior closely enough to be familiar, with the fewest special cases.
