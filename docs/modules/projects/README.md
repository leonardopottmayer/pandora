# Projects Module

> Work tracking in the spirit of Azure Boards and Jira inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: J1 built** (projects, templates, items in a tree, comments, attachments, history, MCP tools).
> Workflows, boards, sprints, queries and reports come next — see the
> [project](../../projects/2026-12-06-projects-module/README.md) and its [spec](../../projects/2026-12-06-projects-module/spec.md).

A project has a key (`PAN`) and a process copied from a template: backlog levels, item types with their
allowed parents, and each type's workflow states. Items are numbered per project (`PAN-12`), hang under
a parent of an allowed type (epic › feature › story › task) and carry a discussion, files and the
history of every change.

## Documentation

- [Overview](en/overview.md) — concepts, rules and the screens.
- [Data model](en/data-model.md) — schema `projects`, tables `prj001`–`prj024`.
- [API reference](en/api-reference.md) — REST endpoints and MCP tools.
- [Implementation status](en/implementation-status.md) — what J1 built and what is left.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Projects.*`, schema `projects`.
- **Frontend:** `client-web/src/modules/projects` — the project list, the item tree and the item drawer.
- **Permissions:** `projects.projects.*` and `projects.items.*` (comments and attachments ride on
  `projects.items.update`), under the `projects` feature flag; the member role gets `projects.*`.
- **Inside a project**, the project role decides: admin, member or reader (§ [Overview](en/overview.md#roles)).
