# Passkeys

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** K1–K3 construídas; K4 construída, aguardando revisão. Iniciado em 2026-12-15.

## Objetivo

Entrar no Pandora com uma passkey (Face ID, Windows Hello, Bitwarden) no lugar da senha e do código TOTP, com
o navegador ou o gerenciador de senhas oferecendo a passkey sozinho na tela de login.

## Decisões

- O WebAuthn fica no **tars**, para **.NET e Node** juntos, no padrão do tars: abstrações, um serviço central e
  um adaptador por biblioteca (Fido2NetLib, SimpleWebAuthn), com espaço para um motor nosso.
- Entrar com passkey **dispensa o TOTP**: a passkey já é dois fatores.
- A tela de login tem **um botão e a sugestão do próprio navegador** no campo de usuário.
- Credenciais descobríveis, verificação do usuário obrigatória, sem atestação.
- Adicionar ou remover uma passkey pede a senha de novo; os dois mandam um e-mail de segurança.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| K1 | Pacotes .NET no tars, `spec/passkeys.md` e vetores de conformidade | construída (tars `feat/passkeys`) |
| K2 | Pacotes Node no tars (releases com o usuário) | construída (tars `feat/passkeys`) |
| K3 | Backend do Pandora: `idt012`, endpoints, eventos | construída |
| K4 | Front do Pandora: tela de login e card na Segurança | construída, aguardando revisão |
