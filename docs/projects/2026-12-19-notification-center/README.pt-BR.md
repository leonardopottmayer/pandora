# Central de notificações

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** N1 e N2 construídas. Iniciado em 2026-12-19.

## Objetivo

Um sino na barra do topo com as notificações do usuário, que chegam na hora por Server-Sent Events, e
processos longos (uma importação lida pela IA) mostrados como uma notificação que muda no lugar,
enquanto a tela que os iniciou mostra cada fase. E-mail e Telegram recebem o fim do processo, com link.

## Decisões

- "No app" é um canal do Channels, com as mesmas preferências (N-D1).
- SSE pelo `Web.Realtime` do Tars, lido com `fetch` para o token ficar no header (N-D2, N-D3).
- Uma notificação por processo, atualizada no lugar; só o fim vai para e-mail/Telegram (N-D4).
- Os módulos informam o progresso pelo `IProcessNotifier`, dentro do processo (N-D5).
- As notificações ficam guardadas para sempre como histórico; de um processo, só o último estado (N-D7).

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| N1 | Backend: canal `app`, `chn008`, `IProcessNotifier`, SSE, API, MCP, testes | construída |
| N2 | Frontend: sino, histórico, coluna nas preferências, `useProcess`; docs estáveis | construída |
