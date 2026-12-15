# Biblioteca

[Projetos](../README.md) · [English](README.md) · [Spec](spec.md)

> **Status:** L1, L2 e L3 concluídas; L4 adiada (2026-12-16). Iniciado em 2026-12-15.

## Objetivo

Uma biblioteca para todo arquivo que o Pandora guarda, no módulo Files ao lado do catálogo. Pastas,
renomear, tags, busca e download num lugar só; Notes, Finances, Projects e Quadros guardam só uma
referência a um arquivo da biblioteca em vez de guardá-lo eles mesmos. Depois, o Pandora Desktop mantém
uma cópia de pastas escolhidas num disco.

## Decisões

- A biblioteca fica **dentro do Files**, ao lado do catálogo (D1, escolhida pelo usuário).
- D2–D8 (ver a [spec](spec.md#2-decisions)): sempre ligada, desvincular sem apagar,
  sem apagar o que está em uso, uma pasta por módulo, mesmos ids, migrations SQL, tags já.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| L1 | Biblioteca no Files: tabelas, porta, usos, API, tags, página, ferramentas | concluída |
| L2 | A mídia do Notes entra (mesmos ids) | concluída |
| L3 | Finances, Projects e Quadros entram, com o seletor | concluída |
| L4 | Cópia de pastas escolhidas para um disco pelo Desktop | adiada |
