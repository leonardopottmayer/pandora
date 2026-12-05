# Módulo Metas (Goals)

> Tudo o que o usuário quer medir — hábitos, limites e alvos com prazo — dentro do monolito modular
> Pandora.
> 🇺🇸 [English version](../README.md).
>
> **Status: G1 implementada** (metas manuais, registros, painel Hoje, detalhe da meta). Finances,
> lembretes e o Assistant vêm em seguida — ver [product-plan.md](product-plan.md).

Uma meta é um número, uma regra e um período: "pelo menos 3 L de água por dia", "no máximo R$ 600 de
delivery por mês", "chegar a 78 kg até junho". O usuário registra em qualquer dia (ontem também), e o
painel Hoje mostra como cada meta está: batida, no ritmo, atrás, estourada, com sequência e histórico.

## Como esta documentação está organizada

Como o Files e o Admin, Metas ainda não tem o conjunto por tópico: o [plano de produto](product-plan.md)
([en](../en/product-plan.md)) reúne os conceitos, as regras GO-1 a GO-9, o modelo de dados, a API, as
telas e as fases G1–G4.

## Fatos rápidos

- **Backend:** `Pottmayer.Pandora.Modules.Goals.*`, schema `goals`, tabelas `goa001`–`goa003`.
- **Frontend:** `client-web/src/modules/goals`; a conta de período, situação, ritmo, sequência e
  projeção fica em `lib/goals.ts`, com testes.
- **Permissões:** `goals.goals.*` e `goals.entries.*`, sob a feature flag `goals`.
