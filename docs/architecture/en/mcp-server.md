[← Back to index](../../README.md) · Related: [API keys](../../modules/identity/en/api-keys.md), [API documentation](api-docs.md), [How Pandora is wired to Tars](tars-wiring.md)

# MCP server

> **Status:** built (2026-12-06): 335 tools in Agenda, Finances, Notes, Goals, Projects, Communications,
> Channels and Integrations (read only); Projects joined with its J1 and grew with J2 to J6 (94 tools, [its API](../../modules/projects/en/api-reference.md#mcp-tools)); Whiteboards joined in its rebuild (2026-12-11, 22 tools: boards, history, picture, templates, packs, and item edits in the document's format); Files postponed (§8). Not yet checked in staging. Project P4 of the MCP track: after
> [API keys](../../modules/identity/en/api-keys.md) (P1) and the [API documentation](api-docs.md) (P2),
> before the skills, plugin and "Connect agent" screen (P5) and OAuth (P6).

## 1. Goal

An AI agent (Claude Code, Claude Desktop, Cursor) connects to Pandora with an API key and works with
the user's data through tools: lists their tasks, records an expense, edits a page, logs a goal entry.
The agent does what the key allows, and nothing more.

Out of P4:

- OAuth (P6): P4 only takes `X-Api-Key`.
- The "Connect agent" screen with copy-paste snippets, skills and the plugin (P5). P4 documents the
  connect command only in this file (§9).
- Resources and prompts: P4 serves tools only.

## 2. What exists today

- The Assistant module has 32 tools in Agenda, Finances, Notes and Goals (`IAssistantTool`). They take
  names (the list "groceries", the task "trip"), resolve them to ids and answer with a localized
  sentence for a chat. An agent needs ids and data instead.
- Every command declares its permission with `[RequiresPermission]` (302 files) and the authorization
  gate checks it, for a session and for a key alike.
- The modules declare 83 write permissions (create, update, delete) and 48 read permissions.
- API keys (P1) authenticate with `X-Api-Key`, carry effective permissions (owner ∩ key) and write one
  usage-log row per request, with an *operation* column that the P1 spec already reserves for
  `mcp <tool>`.

## 3. Decisions

| # | Decision | Chosen |
|---|---|---|
| 1 | Which modules | **The user's data:** Agenda, Finances, Notes, Goals, Communications, Files, Channels, and Integrations (read only). Files was later postponed (§8). Out: Admin, Identity (account security already refuses keys) and Assistant. |
| 2 | How a tool is defined | **The official SDK's attributes:** one class per resource in the module's Presentation, `[McpServerTool]` methods that send the module's command or query and return its DTO. The tools share the use cases with the Assistant, not its definitions. |
| 3 | What `tools/list` shows | **Only what the key may use:** filtered by the key's effective permissions and the feature flags. |
| 4 | Tools that change or delete data | **MCP annotations** (`readOnly`, `destructive`, `idempotent`); the client decides when to ask the user. No extra `confirm` argument. |
| — | What goes to Tars | **The error mapping and the permission filter** (step T1, new package `Pottmayer.Tars.Ai.Mcp`): Tars owns `Result`/`Error` and the permissions, so it translates both to MCP for any app. Everything else is Pandora's. |
| — | Agreed at the start of the track | A coverage test fails when a write permission of a module in scope has no tool (§7). |

## 4. The endpoint

| | |
|---|---|
| Route | `/api/mcp` (under `/api/`, already proxied by nginx and Vite) |
| Transport | Streamable HTTP, **stateless**: every request stands alone, no MCP session kept on the server |
| Packages | `ModelContextProtocol.AspNetCore` and `Pottmayer.Tars.Ai.Mcp` in the Host; module Presentations reference `Pottmayer.Tars.Ai.Mcp` (which brings `ModelContextProtocol` and its attributes) |
| Authentication | API key only (`X-Api-Key`, scheme `ApiKey`). A request without a valid key gets 401 |
| Rate limit | Its own `mcp` policy, 600 requests a minute per API key (`Pandora:RateLimiting:Policies:mcp`) |
| Usage log | One row per request. *Operation* is `mcp <tool>` for `tools/call` and `mcp <method>` for the rest (`mcp tools/list`, `mcp initialize`) |

Stateless means one HTTP request per JSON-RPC message, so the tool name is known inside the request:
the MCP handler stores it on the `HttpContext` and `ApiKeyUsageMiddleware` reads it when it writes the
row, instead of the route template.

The server reports its name `pandora` and the backend's version.

## 5. Tools

### 5.1 Shape

```csharp
[McpServerToolType]
public sealed class TaskTools(ISender sender, ICurrentUser user)
{
    [McpServerTool(Name = "agenda_create_task", Destructive = false), Description("Creates a task in a list.")]
    [RequiresPermission(AgendaPermissions.Tasks.Create)]
    public async Task<TaskDto> CreateAsync(Guid listId, string title, ..., CancellationToken ct) =>
        (await sender.Send(new CreateTaskCommand(new CreateTaskInput(user.Id, listId, title, ...)), ct)).Unwrap();
}
```

- **One class per resource**, in `Presentation/Mcp/`, like a controller. A module registers its
  assembly once; the Host adds every module's tools.
- **Name:** `<module>_<verb>_<resource>`, snake case, at most 64 characters: `agenda_create_task`,
  `finances_list_transactions`, `notes_update_page`.
- **Description:** one or two sentences in English: what the tool does and when to use it rather than
  a sibling tool. Parameters get a `[Description]` when the name does not say enough (formats, units,
  what `null` means).
- **Arguments are ids.** The agent finds ids through the read tools; no name matching as in the
  Assistant. Dates are ISO-8601; money keeps the DTO's representation.
- **Result:** the use case's DTO, serialized by the SDK as structured content plus text JSON.
  A `TimeOnly` goes out as `08:00:00`; the `tools/list` filter drops its `"format": "time"` from the
  schemas, since JSON Schema reads that format as a time with an offset and Claude Code would refuse the result.
- **Errors:** `Unwrap()` (Tars) returns the value of a successful `Result` and turns a failed
  one into a tool error (`isError: true`) whose text is the Tars error code
  and message (`Agenda.TaskNotFound: …`). A refused permission is a tool error too, not an HTTP 403.

### 5.2 Which tools

- **Writes:** one tool per user action that the REST API offers in the modules in scope. Every write
  permission is covered (§7).
- **Reads:** a `list` tool per resource the agent needs ids from, and a `get` tool when the list does
  not carry the details (a page's blocks, a transaction's splits). Lists take the same filters and
  paging as their REST endpoint.
- Integrations: read only (which accounts are connected). Connecting an account is an OAuth flow in
  the browser and stays there.
- Files: postponed (§8). When it comes, the user's catalog; the desktop agent's calls (scan uploads)
  stay on the device REST API.

### 5.3 Annotations

| Kind | Annotations |
|---|---|
| Read (`list`, `get`) | `readOnly` |
| Create | none (not read only, not destructive) |
| Update, archive, move | `idempotent` when sending it twice leaves the same state |
| Delete, revoke, empty trash | `destructive`, plus `idempotent` |

Tools are `openWorld: false` (Pandora's data only), except those that reach an outside provider:
the Google sync tools in Agenda, the mailbox tools in Communications that talk to the mail
provider (sending included) and `channels_send_test`.

### 5.4 The guide

A tool's description holds a sentence or two, and its schema says a parameter is a string or an
object. What the agent cannot learn from them (the shared conventions, a Notes page's block document,
which investment movements move cash) is in the **`pandora_guide`** tool, so an agent works without
reading Pandora's code
([project](../../projects/2026-12-06-mcp-agent-onboarding/README.md)):

- `pandora_guide()` lists the topics; `pandora_guide("<topic>")` returns one, as Markdown. An unknown
  topic is a tool error that lists the valid ones.
- Topics: `overview`, `notes-blocks`, `finances-investments`, `whiteboards`. Each is a file in
  `Host/Mcp/Guide/<topic>.md`, embedded in the Host, and named in `GuideTools.Topics` with its summary.
- It needs no permission: every key sees it.
- The server's **instructions** (sent with `initialize`, which every client reads) say in a paragraph
  what Pandora is, that tools take ids, and which topic to read before which work.

A new topic is a Markdown file plus a line in `GuideTools.Topics`. Write it for an agent: the rule,
then the JSON it sends; nothing a tool's description already says.

## 6. Permissions

- Each tool method declares the permissions its use cases require with `[RequiresPermission]` (the
  same attribute as the commands); a tool that reads a list before writing declares both.
- `tools/list` keeps a tool only when the key's effective permissions hold all of them and their
  features are on. Tars's `AddTarsMcpPermissions()` registers the SDK filters that do this, reading the
  same `IPermissionChecker` the gate uses.
- `tools/call` of a tool the key may not use answers as if the tool did not exist. The command checks
  its permission again when it runs, so the filter is a convenience, never the only guard.

## 7. Coverage test

An integration test lists every write permission (create, update, delete and the module-specific
write actions) declared by the modules in scope and fails for any that no MCP tool declares.

- **Exclusions** are a dictionary in the test, permission → reason (for example, the Integrations
  connect flow: "OAuth in the browser"). Adding one is a reviewed choice.
- **Pending modules:** while P4 is being built, a module not reached yet is listed as pending. The
  list is empty when P4 ends.

The test also checks that tool names are unique, match `^[a-z]+_[a-z_]+$` and are at most 64
characters, and that every tool has a description.

## 8. Steps

Branch `feat/mcp-server`; this spec is the first commit; one commit per step.

| Step | What |
|---|---|
| T1 | Tars: new package `Pottmayer.Tars.Ai.Mcp` with `Unwrap()` and `AddTarsMcpPermissions()` (list and call filters), tests and docs; released (0.10.0) before M1. |
| M1 | Infra: package, `/api/mcp`, key-only authentication, list filter, usage-log operation, coverage test (every other module pending), and **Goals** as the pilot module. Integration tests with the SDK's client: a `listed` key sees only its tools, a call creates data, an error comes back as a tool error, no key gets 401. |
| M2 | Agenda |
| M3 | Finances |
| M4 | Notes |
| M5 | Communications |
| M6 | Files: the **library** only (`files_*`, spec 2026-12-15-library, L1). The catalog is set up from Pandora Desktop, so its write permissions are exclusions in the coverage test. |
| M7 | Channels |
| M8 | Integrations (read) |
| M9 | Docs: status here, index, tars-wiring, and the API keys spec pointing here |

Verified at the end: the full backend suite, and in staging, Claude Code connected with a key creating
and listing real data.

## 9. Connecting an agent

Claude Code:

```
claude mcp add --transport http pandora https://<host>/api/mcp --header "X-Api-Key: pdk_…"
```

Any client that speaks Streamable HTTP takes the same URL and header. P5 puts these snippets on the
"Connect agent" screen.

## 10. Not in P4

- Tools for Admin, Identity and the Assistant.
- Tools for the Files catalog (search, review), if ever wanted outside the desktop.
- MCP resources (pages as documents) and prompts.
- Stateful sessions, server-to-client notifications and progress.
- A per-tool usage view: the key's usage log already shows `mcp <tool>`.
