# App instalado (PWA)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** P1 construída, ainda não conferida num iPhone. Iniciado em 2026-12-19.

## Objetivo

O Pandora no celular parece app, não site: instalado na tela de início, sem zoom ao tocar num campo,
uma barra inferior para as telas do dia a dia e um aviso quando chega uma release.

## Decisões

- **PWA primeiro** (P-D1). Não precisa de conta de desenvolvedor da Apple nem de Mac, e melhora a web
  também. Um casco nativo (Capacitor) ou um app React Native continua possível depois; estas correções
  vão junto.
- **Campos com 16px em telas de toque**, no CSS (P-D2). `maximum-scale=1` também tira o zoom, mas no
  Android bloqueia o zoom de pinça.
- **Barra inferior com atalhos escolhidos pelo usuário**, até quatro, mais "Mais" (P-D3), guardados em
  `idt003.mobile_shortcuts`. Padrão: Início, Transações, Agenda hoje, Notas.
- **Service worker escrito à mão** (P-D4): página pela rede primeiro, assets com hash em cache, nunca a
  API; um worker novo por release e um aviso para recarregar. `vite-plugin-pwa` ficou de fora:
  dependência grande que pré-carrega telas que talvez nunca abram.
- **Web push depois** (P-D5), como canal `web-push` no Channels (VAPID, inscrições por aparelho). Exige
  iOS 16.4+ e o app na tela de início. Não construído.
- **Voltar fechando o drawer "Mais": não construído** (P-D6). Exigiria entradas extras no histórico ao
  lado das do router; o iOS standalone não tem botão voltar, e o voltar do Android vai para a tela
  anterior.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| P1 | Viewport, safe areas, cor do tema, sem zoom de toque ou de campo, barra inferior + atalhos (Identity), service worker, recarregar num chunk que sumiu, docs | construída |
| P2 | Web push pelo Channels | proposta |

## Docs estáveis alterados

- [Arquitetura do frontend](../../architecture/pt-BR/frontend.md): app instalado.
- [Design do frontend](../../../client-web/DESIGN.md): telas pequenas.
- Identity [preferências](../../modules/identity/pt-BR/preferences.md),
  [modelo de dados](../../modules/identity/pt-BR/data-model.md), [API](../../modules/identity/pt-BR/api-reference.md).
