# Leitor de recibos

[Projetos](../README.md) · [English](README.md) · [Spec](spec.md)

> **Status:** em revisão (PR para a dev). Iniciado em 2026-12-16.

## Objetivo

A foto ou o PDF de um recibo vira uma despesa na Caixa de entrada do Financeiro, lida por IA, com o
recibo já anexado. Desligado por padrão: o arquivo só vai para o provedor de IA do usuário (Gemini)
quando ele liga a leitura automática ou clica em "Ler com IA" num arquivo.

## Decisões

- Leitura automática só com uma configuração do usuário, **desligada por padrão**; o botão manual
  funciona sempre (D1).
- O cartão vem do final do cartão no recibo; sem correspondência, fica sem conta (D2).
- Possíveis duplicados são marcados, com o aviso que a Caixa de entrada já tem (D3).
- D4–D6 (ver a [spec](spec.md#2-decisions)): preferências no Finances, origem `manual`, falha mantém o
  arquivo na fila.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| R1 | Backend: preferências, leitura por IA, despesa pendente com o recibo, duplicados, tools, testes | concluída |
| R2 | Frontend: chave na configuração, "Ler com IA", escolha de conta, aviso de duplicado; docs estáveis | concluída |
