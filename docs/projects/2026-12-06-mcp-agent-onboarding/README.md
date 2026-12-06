# MCP agent onboarding (P5)

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** planned. Started 2026-12-06.

## Goal

Connecting an agent to Pandora takes one copy-paste, and the agent knows how to use the tools well from
the first request.

## Decisions

- A Claude Code **plugin** in this repository, which is also its marketplace, carrying the MCP server
  configuration and the skill.
- The plugin reads the URL and the key from two environment variables, `PANDORA_URL` and
  `PANDORA_API_KEY`; nothing secret or environment-specific is committed.
- **One `pandora` skill** with the shared rules, and one reference per module read only when needed.
- **Connect agent** lives in the API key secret modal (filled-in commands for agent keys), plus a button
  on the API keys page with a placeholder key.
- Files are attached with `curl` to the existing REST upload endpoints, taught by the skill; no upload
  tool in MCP. Works only with the plugin.

## Steps

| Step | What | State |
|---|---|---|
| S1 | Marketplace, plugin, `.mcp.json` | planned |
| S2 | Skill and the seven module references | planned |
| S3 | Connect agent tabs in the web app | planned |
| S4 | Stable docs | planned |

## Outcome

Filled when done.
