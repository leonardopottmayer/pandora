# Internet exposure

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** paused (noted 2026-12-06, nothing started). No spec yet.

## Goal

Pandora reachable from outside home over HTTPS, at its own domain, through a Cloudflare Tunnel. Phase 2
of the [homelab deploy](../../deployment/homelab-deploy.md).

## Why it was noted

OAuth for agents (P6 of the MCP track) needs it: claude.ai, Claude Desktop and the mobile app call
`/api/mcp` from Anthropic's servers, not from the user's machine. So P6 waits for this project.

## Known so far

- The plan is in [homelab deploy, phase 2](../../deployment/homelab-deploy.md): DNS zone to Cloudflare,
  subdomain, `cloudflared` on the homelab, Cloudflare Access, CORS and production URLs.
- Cloudflare Access in front of everything would block Anthropic's servers. When P6 comes, Access must
  let through only the paths OAuth and MCP need (`/api/mcp`, `/.well-known/…`, the authorization
  endpoints), which Pandora's own OAuth then protects.
- Most steps happen in the Cloudflare and domain registrar panels, by the user.

## Outcome

Filled when done.
