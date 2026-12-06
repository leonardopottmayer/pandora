# MCP agent onboarding (P5): spec

[Summary](README.md) · [Português](spec.pt-BR.md)

## 1. Goal

Connecting an agent to Pandora takes one copy-paste, and the agent knows how to use the tools well from
the first request. P5 of the MCP track, after the [MCP server](../../architecture/en/mcp-server.md) (P4).

Today the agent connects with a `claude mcp add` that is written only in the MCP doc (§9), with the URL
and the key typed by hand, and it learns the 241 tools from their descriptions alone: it does not know
that an installment purchase is one transaction, that a page is made of blocks or what a goal's period
means.

## 2. Scope

In:

- A **Claude Code plugin** in this repository, which is also its marketplace: the MCP server
  configuration and the skill.
- A **`pandora` skill**: the rules every module shares, plus one reference per module with its concepts
  and recipes.
- **Connect agent** in the web app: the API key secret modal shows the commands, filled in; a button on
  the API keys page shows the same instructions for an existing key.
- **Attaching files**: MCP carries no files, so the skill teaches the agent to send them with `curl` to
  the upload endpoints the web app already uses, which take the same key. Only with the plugin, which
  puts the URL and the key in the agent's environment.

Out:

- An upload tool in MCP (for example a temporary, single-use upload URL): only if attaching is needed
  without the plugin.
- OAuth, and with it Claude Desktop and claude.ai, which do not send a custom header (P6).
- Tools or skill content for Files (MCP M6 postponed).
- Any change to the MCP server or the tools.

## 3. Plugin

### Layout

```
.claude-plugin/
  marketplace.json          the repository as a marketplace with one plugin
plugins/pandora/
  .claude-plugin/plugin.json
  .mcp.json
  README.md                 install, the two variables, how to update
  skills/pandora/
    SKILL.md
    references/
      agenda.md  finances.md  notes.md  goals.md
      communications.md  channels.md  integrations.md
```

### Server configuration

`.mcp.json` declares one server, `pandora`, of type `http`:

- URL `${PANDORA_URL}/api/mcp`.
- Header `X-Api-Key: ${PANDORA_API_KEY}`.

`PANDORA_URL` is the base URL of the Pandora instance, without `/api` and without a trailing slash
(`https://pandora.example.com`, `http://localhost:8731`). Nothing environment-specific or secret is
committed.

A second environment at the same time (staging next to prod) is added with `claude mcp add` under
another name; the skill works with either, since it names tools by their short name.

### Install

```
/plugin marketplace add leonardopottmayer/pandora
/plugin install pandora@pandora
```

Both variables must exist in the environment Claude Code starts from. Updating is `/plugin marketplace
update pandora`.

## 4. Skill

### SKILL.md

Its description makes it trigger on any request about the user's Pandora data (tasks, calendar,
money, notes, goals, email, channels, connected accounts). The body is short and holds what every
module shares:

- What Pandora is and one line per module, with the tool prefix (`agenda_`, `finances_`, …).
- Ids are GUIDs found with the module's `list_`/`get_` tools; never guess one.
- Dates are `YYYY-MM-DD`, times are ISO 8601 with offset, and the user's time zone comes from their
  profile.
- Enum values are kebab-case (`in-progress`, `at-least`); an unknown value is a tool error.
- A failed call returns a tool error with the use case's code (`Goals.NotFound`); read it, fix the
  input, do not retry blindly.
- Tools marked destructive (delete, send) are confirmed with the user first.
- The key is in `PANDORA_API_KEY`: use it only as `$PANDORA_API_KEY` in a command, never print it.
- The key may not allow every tool: a tool missing from the list is not allowed, not broken.
- Which reference to read for which module, and to read it before the first write in that module.

### references/<module>.md

One per module with tools, read only when the task touches it. Each has:

- **Concepts**: the module's words and how they relate, as the tools expose them.
- **Recipes**: the common requests as a short sequence of tool calls.
- **Pitfalls**: what an agent gets wrong without being told.

Minimum content, to be checked against the tools while writing:

| Module | Must cover |
|---|---|
| Agenda | Task lists and tasks; status and priority values; reminders vs events; recurring events and the delete scope (`this`, `this-and-future`, `all`; MCP defaults to `all`). |
| Finances | Accounts, cards and statements; expense, income and transfer; installments as one purchase; categories and tags; recurrences and the inbox; investments; why amounts are positive with a kind. Attaching a receipt: `curl -H "X-Api-Key: $PANDORA_API_KEY" -F file=@<path> -F kind=<kind> -F transactionId=<id> "$PANDORA_URL/api/v1/finances/attachments"` (or `pendingTransactionId`, `cardStatementId`, or none to queue it); limit 25 MB. |
| Notes | Spaces, folders, pages; content as text (markdown) or blocks; append vs update (update without content keeps the blocks); links and tags. Uploading an image: `curl` to `$PANDORA_URL/api/v1/notes/media` with `file` and optional `folderId`, then use the returned media in a block. |
| Goals | Kinds, shapes, rules and periods; entries on any past day; Finances-sourced goals are read-only. |
| Communications | Accounts and folders; reading and searching; drafts vs send (send is destructive and reaches the provider); rules. |
| Channels | What a channel is; preferences and quiet hours; `channels_send_test` really sends. |
| Integrations | Read only: which accounts are connected; connecting one is done in the web app. |

### Keeping it current

The skill is part of the product. A change to an MCP tool (new, renamed, new argument, new rule)
updates the module's reference in the same piece of work; [the MCP doc](../../architecture/en/mcp-server.md)
says so.

## 5. Connect agent in the web app

### In the secret modal

`ApiKeySecretModal` (shown after create and rotate) keeps what it has (warning, secret, copy). When the
key's kind is `agent`, it adds three tabs below, every snippet with its copy button and filled in with
the secret and the current origin (`window.location.origin`; `/api` is proxied by nginx in production and
by Vite in development):

| Tab | Content |
|---|---|
| Plugin | Set the two variables: `setx` lines (Windows) and `export` lines (Linux/macOS), with a note that the terminal and Claude Code must be reopened after `setx`. Then the two `/plugin` commands. |
| Claude Code | `claude mcp add --transport http pandora <origin>/api/mcp --header "X-Api-Key: <secret>"`, for those who do not want the plugin (no skill). |
| Other clients | The URL and the header, and the `mcp.json` entry for Cursor. A line saying Claude Desktop and claude.ai need OAuth, which comes later. |

Keys of kind `integration` see the modal as today.

### On the API keys page

A **Connect agent** button in the page header opens the same tabs in a modal, with `pdk_…` in place of
the secret and a line saying the real one is shown only when a key is created or rotated.

The tabs are one component used by both modals. Texts go through i18n (pt-BR and en).

## 6. Steps

| Step | What | Done when |
|---|---|---|
| S1 | Marketplace, plugin manifest, `.mcp.json`, plugin README | In staging, Claude Code installs the plugin from the repository, connects with the two variables and lists the tools. Confirms the variables are expanded in the URL and the header; if not, stop and revisit the decision. |
| S2 | `SKILL.md` and the seven references | In staging, real requests come out right without correcting the agent: an installment purchase on a card, a page with headings and a checklist, a goal entry for yesterday, moving a task to in progress, attaching a local PDF to a transaction. |
| S3 | Connect agent tabs in the secret modal and the page button | Frontend tests for the tabs (agent vs integration, filled snippets, placeholder on the page); checked in the browser. |
| S4 | Stable docs | See §8. |

## 7. Testing

- S1 and S2 are checked by hand in staging with Claude Code; there is nothing to unit test in a
  manifest or a skill. The result of each request in S2 is recorded in the project README.
- S3: component tests next to `ApiKeysPage.test.tsx`; the browser check is reported.
- The backend is not touched; its suite does not need to run.

## 8. Stable docs to update

- [MCP server](../../architecture/en/mcp-server.md) (en, pt-BR): §9 points to the plugin and the connect
  tabs; the rule that a tool change updates its skill reference; status line.
- [API keys](../../modules/identity/en/api-keys.md) (en, pt-BR): the connect tabs in the secret modal and
  the Connect agent button.
- [Documentation index](../../README.md): the MCP entry mentions the plugin.
- This project's README: outcome and status; the [projects index](../README.md).
