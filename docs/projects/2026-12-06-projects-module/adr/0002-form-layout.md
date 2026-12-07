# ADR 0002 — A type's form layout is hidden system fields plus field order

- **Status:** accepted (J2, 2026-12-06)
- **Context:** the spec lists `prj004.form_layout jsonb` for a free form layout per type.
- **Decision:** J2 drops `form_layout`. A type's form is the system fields minus `hidden_system_fields`
  (title, state and parent never hide), followed by the type's custom fields in `prj008.position` order.
- **Why:** with one user, groups, columns and sections are layout nobody asked for yet, and a free-form JSON layout
  needs its own editor and validation. Hiding fields and ordering custom fields covers the "Spike" case of J2.
- **Consequences:** sections or columns on the form, if ever needed, come as a new nullable column with a default
  that reproduces today's form.
