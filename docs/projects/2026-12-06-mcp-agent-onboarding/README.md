# MCP agent onboarding: the guide tool

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** done (started and finished 2026-12-06).

## Goal

An agent connected to the MCP server works with Pandora from the server alone: what it needs to know
beyond each tool's description comes from the server, not from reading Pandora's code.

## Why

Writing a full Notes page through MCP (2026-12-06) needed `blocks.md` and `lib/blocks.ts`: the
`content` parameter only says "a block document", and the server accepts any props, so a wrong one is
saved and only shows up broken on screen. Recording yield on a CDB needed the investments doc to know it
is a reported value, not an `income` movement.

## Decisions

- **A tool, not MCP resources or a client skill.** Every client calls tools; resources and skills
  depend on the client. Same shape as other servers' `guide` tools: no topic lists them, a topic
  returns Markdown.
- **The server instructions point to it.** `initialize` carries one paragraph: what Pandora is, ids
  from the list tools, which topic before which work.
- **Topics live in the Host** (`Host/Mcp/Guide/*.md`, embedded), beside the MCP registration, written
  for an agent: the rule, then the JSON. Moving a topic to its module comes when a module wants to own
  one.
- **No permission:** every key can read how the tools work.
- **Three topics to start**, from what was actually missing: `overview`, `notes-blocks`,
  `finances-investments`.

## Steps

| Step | State |
|---|---|
| `pandora_guide` tool, topics, server instructions, integration test, docs | done, branch `feat/mcp-guide` |

## Outcome

- Built: `pandora_guide` (`Host/Mcp/GuideTools.cs`), the three topics, the server instructions, and a
  test that the instructions name the guide, the index lists the topics, a topic is served and an
  unknown one is a tool error.
- Follow-up the same day (branch `feat/notes-block-props`): create and update refuse a prop a known
  Notes block type does not take, or a wrong value (`BlockProps`,
  [blocks §1](../../modules/notes/en/blocks.md)); the `notes-blocks` topic says so.
- Left for later: a media upload tool, page appearance (width, cover), more topics as agents need them.
- Stable docs updated: [MCP server §5.4](../../architecture/en/mcp-server.md#54-the-guide).
