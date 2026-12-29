# Finances: coleções

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** construído, em revisão. Aberto em 2026-12-29. A descrição estável é [Coleções](../../modules/finances/pt-BR/collections.md).

## Objetivo

Uma caixinha para colocar lançamentos: "Praia 2026/27" guarda tudo que foi gasto na viagem, não importa a
conta, o cartão ou a categoria, e mostra o total.

## Decisões

Escolhidas pelo usuário em 2026-12-29:

- Separadas das tags: mesma mecânica, outro propósito.
- O nome é **Coleções**, porque agrupa receitas além de gastos.
- Um lançamento pode estar em **várias** coleções.
- Sem período e sem limite de gastos: só nome e cor.
- Os valores seguem as regras que as telas do Finances já usam. Nenhuma regra de cálculo nova.

## Como funciona

- **Dados:** `fin030_collection` (nome único por usuário, cor) e `fin031_collection_transaction`
  (`collection_id`, `transaction_id`, par único). Excluir uma coleção remove só os vínculos.
- **API:** CRUD em `/collections`; incluir e remover lançamentos em lote; `GET /transactions` filtra por
  coleção. Permissões `finances.collections.*`, eventos de auditoria e tools MCP, como nas tags.
- **Totais:** gasto, recebido e saldo por moeda, com o mesmo cálculo dos gráficos (`LedgerAnalytics`):
  receitas, despesas e estornos efetivados; transferências e pagamentos de fatura não contam.
- **Telas:** a lista de coleções; a página da coleção com os totais, o gasto por categoria e os
  lançamentos; na lista de lançamentos, selecionar vários e "Adicionar à coleção"; um campo Coleções no
  formulário e no painel do lançamento. Em compra parcelada, a escolha do formulário vale para todas as
  parcelas.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| C1 | Backend: migrations, API, totais, tools, testes | construída |
| C2 | Telas, docs estáveis do Finances | construída |
