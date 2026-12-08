# Módulo Projects

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** em andamento. Início em 2026-12-06; J1 a J6 construídas na `feat/projects-module`.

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
- **A J1 cria só as tabelas que usa** (`prj001`–`prj005`, `prj012`, `prj014`, `prj015`, `prj023`,
  `prj024`); as demais tabelas da spec vêm com as etapas delas, em migrations novas.
- **Anexos usam o armazenamento compartilhado**: `prj024_file_blob` tem o mesmo formato das tabelas de
  blob dos outros módulos (`MapFileBlobs`), não o `(attachment_id, content)` da spec.
- **Editar um item é um `PUT` com todos os campos e a versão** com que foi carregado, não o `PATCH` da
  spec; a tool MCP `projects_update_item` junta os argumentos recebidos ao item atual.
- **O papel member recebe `projects.*`** por uma migration em `admin`, como no Goals.
- **Rich text para agentes é texto simples**: as tools MCP recebem e devolvem texto (`#`, `-`, `1.`),
  convertido em blocos do Notes.
- **A J2 foi construída em paralelo** por três agentes (backend do fluxo, backend dos campos customizados,
  frontend) sobre um commit de contrato comum (5c6a4d75), juntados na branch.
- Registros de decisão da J2 (em inglês): [0001 — motor de campos dentro do Projects](adr/0001-field-engine-inside-projects.md),
  [0002 — layout do formulário](adr/0002-form-layout.md), [0003 — regras do fluxo](adr/0003-workflow-rules.md).
- **A J3 foi construída por dois agentes** (backend, frontend) sobre um contrato em markdown; registro de decisão
  [0004 — o que os boards deixam para depois](adr/0004-boards-scope.md) (em inglês).
- **A J4 foi construída do mesmo jeito**; registro de decisão [0005 — rank, sprints e o que a J4 deixa de fora](adr/0005-planning-scope.md) (em inglês).
- **J5** por três agentes (itens, consultas, frontend); registro de decisão [0006 — consultas](adr/0006-queries.md) (em inglês). O OData espera o projeto de OData.
- **Status do desenvolvimento e passagem de bastão** (onde parou, como retomar, pendências): [STATUS.md](STATUS.md) (em inglês). Contratos das etapas: [contracts/](contracts/).
- **J6** construída nesta sessão, em sequência (sem agentes); registro de decisão [0007 — relatórios a partir do histórico](adr/0007-reports-from-history.md) (em inglês).
- **Troca de chave** depois da J6: a chave do projeto pode mudar, as antigas viram apelidos; [0008 — apelidos de chave](adr/0008-project-key-aliases.md) (em inglês).

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| J1 | Projetos, numeração, membros, templates, itens, hierarquia, comentários, anexos, histórico | construída (43effbee) |
| J2 | Workflows e o editor de processo | construída |
| J3 | O motor de boards, boards kanban | construída |
| J4 | Backlogs, sprints, capacidade, o board da sprint | construída |
| J5 | Consultas (montador de filtros, sintaxe de texto), edição em lote, vínculos, OData | construída |
| J6 | Relatórios, gráficos de consulta, dashboards, roadmap | construída |
| J7 | Integrações: Assistant construído; Agenda e Notes foram para [ideias futuras](../../modules/projects/pt-BR/implementation-status.md#ideias-futuras) (o resto do §9 descartado) | construída (Assistant) |

## Resultado

Preenchido ao terminar.
