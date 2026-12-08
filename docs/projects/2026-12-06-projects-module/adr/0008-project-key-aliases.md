# ADR 0008 — A project key can change; the old keys stay as aliases

- **Status:** accepted (between J6 and J7, 2026-12-07)
- **Context.** The spec fixed the project key forever, because item keys (`PAN-12`) are shared in links, history,
  rich text and outside Pandora. A typo or a renamed product left the key wrong for good.
- **Decision.** An admin can change the key (`PUT /{key}` with `key`, MCP `projects_update_project` with `newKey`).
  The old key goes to `prj026_project_key_alias` and keeps resolving: `/projects/OLD`, `OLD-12` in REST, MCP and the
  item routes all reach the project, and answers always carry the current key.
  - Chosen over keeping the key fixed (the typo stays) and over a rename without aliases (every link shared before
    breaks).
- **Rules.**
  - A key is unique across current keys and aliases of every project; an alias stays reserved until the project is
    deleted (cascade). The same project may take an old key back, which drops that alias.
  - Queries that name an old item key (`key = OLD-12`, `parent = OLD-3`) are translated to the current key when
    compiled.
  - Item history and rich text keep the text written at the time (`OLD-12`); it still resolves, so nothing is
    rewritten.
