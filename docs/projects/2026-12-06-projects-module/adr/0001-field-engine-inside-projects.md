# ADR 0001 — The custom field engine stays inside Projects for now

- **Status:** accepted (J2, 2026-12-06)
- **Context:** the spec (§4.5, §8.2) describes a shared `IFieldType` engine for Projects' custom fields and the
  future Databases module, and the user asked to watch for structures that belong in tars.
- **Decision:** J2 builds the engine inside `Pottmayer.Pandora.Modules.Projects` as one static class,
  `Domain/Fields/FieldRules`, with a switch per job: config validation and cleanup, value validation and
  normalization, history text. No `IFieldType` interface yet. It moves to a shared place (Pandora shared
  or tars) when Databases starts and becomes its second user.
- **Why:** with one user the right shape of the abstraction is a guess; turning a small, tested switch into an interface later is cheap,
  while a shared package now adds versioning and release work (tars ships through its own release bot).
- **Consequences:** filter operators, SQL expressions, import and export are not part of the engine yet; J5 (queries)
  adds operators to it.
