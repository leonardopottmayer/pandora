# Módulo Projects

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** planejado. Início em 2026-12-06.

## Objetivo

Um gerenciador de trabalho no estilo do Azure Boards e do Jira dentro do Pandora: projetos, tipos de item
e workflows próprios, backlogs, sprints e boards com colunas aninhadas. É o primeiro dos módulos novos a
ser construído, para o resto do plano ser acompanhado nele.

## Decisões

- A [spec](spec.pt-BR.md) é o plano de produto do módulo de 2026-11-07, movido para cá de
  `docs/modules/projects`; as docs estáveis do módulo são escritas quando ele for construído.
- O nome continua **Projects** ("Projetos"), no lugar de `Work` e `Boards`.
- Etapas renomeadas de P1–P7 para **J1–J7**, para não confundir com P1–P6 da trilha do MCP.
- Tudo customizável: tipos de item e a hierarquia entre eles, estados, campos extras e colunas do board
  aninhadas sem limite de profundidade ou largura.
- **Tudo pelo MCP**: cada etapa entrega as suas tools; uma etapa não está pronta enquanto um agente não
  consegue fazer o que a tela faz.
- Itens com abas de Discussão, Anexos, Vínculos e Histórico desde a J1.
- Um só motor de consulta para a tela, a API, o MCP e o OData, com sintaxe de texto na J5; relatórios e
  gráficos de consulta na J6.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| J1 | Projetos, numeração, membros, templates, itens, hierarquia, comentários, anexos, histórico | planejada |
| J2 | Workflows e o editor de processo | planejada |
| J3 | O motor de boards, boards kanban | planejada |
| J4 | Backlogs, sprints, capacidade, o board da sprint | planejada |
| J5 | Consultas (montador de filtros, sintaxe de texto), edição em lote, vínculos, OData | planejada |
| J6 | Relatórios, gráficos de consulta, dashboards, roadmap | planejada |
| J7+ | Membros e as funcionalidades futuras | planejada |

## Resultado

Preenchido ao terminar.
