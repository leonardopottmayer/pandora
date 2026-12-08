# Exposição à internet

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** pausado (anotado em 2026-12-06, nada começado). Sem spec ainda.

## Objetivo

Pandora acessível de fora de casa por HTTPS, no seu próprio domínio, por um Cloudflare Tunnel. Fase 2 do
[deploy no homelab](../../deployment/homelab-deploy.md).

## Por que foi anotado

O OAuth para agentes (P6 da trilha MCP) depende dele: claude.ai, Claude Desktop e o app do celular
chamam o `/api/mcp` a partir dos servidores da Anthropic, não da máquina do usuário. Então a P6 espera
este projeto.

## O que já se sabe

- O plano está no [deploy no homelab, fase 2](../../deployment/homelab-deploy.md): zona DNS na
  Cloudflare, subdomínio, `cloudflared` no homelab, Cloudflare Access, CORS e URLs de produção.
- O Cloudflare Access na frente de tudo barraria os servidores da Anthropic. Quando a P6 vier, o Access
  precisa deixar passar só os caminhos que o OAuth e o MCP usam (`/api/mcp`, `/.well-known/…`, os
  endpoints de autorização), que o próprio OAuth do Pandora passa a proteger.
- A maior parte dos passos acontece nos painéis da Cloudflare e do registrador do domínio, pelo usuário.

## Resultado

Preenchido ao terminar.
