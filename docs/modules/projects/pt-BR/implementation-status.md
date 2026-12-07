[← Projects](README.md) · [English](../en/implementation-status.md)

# Status de implementação

## Construído — J1 (2026-12-06)

- Projetos: criar a partir de um template (basic, agile, scrum), renomear, arquivar, excluir; quem cria é admin.
- Itens: numeração por projeto, árvore pelos pais permitidos, todos os campos de sistema, rich text,
  concorrência otimista, exclusão recusada enquanto houver filhos.
- Comentários, anexos (armazenamento compartilhado, 25 MB) e o histórico de cada mudança.
- 18 tools MCP; o teste de cobertura inclui o módulo.
- Telas: a lista de projetos, a árvore de itens com busca e filtro por tipo, o drawer do item com as abas.
- Testes: unitários do domínio (`Pottmayer.Pandora.Modules.Projects.Tests`), de integração
  (`IntegrationTests/Modules/Projects`, mais um teste MCP) e um teste do frontend para a árvore.

## Construído — J2 (2026-12-06)

- O editor de processo (`/projects/:key/settings/process`, só admin): tipos de item (nível, pais, cor, ícone,
  modelo de descrição, campos de sistema ocultos, ativo), os estados, as transições com motivos e os campos
  customizados; níveis de portfólio; os campos customizados do projeto.
- Fluxos nos itens: só as mudanças permitidas, os motivos da transição, o motivo no item e no histórico.
- Campos customizados de onze tipos no formulário do item e no histórico.
- Mais 18 tools MCP (36 no módulo).
- Testes: unitários das regras de fluxo e de campos, de integração do processo, dos campos e das tools MCP, e
  o tipo "Spike" do objetivo da etapa.

## Ainda não

| Etapa | O quê |
|---|---|
| J3 | Boards com colunas e raias aninhadas |
| J4 | Backlogs e ordenação, sprints, capacidade |
| J5 | Consultas (filtros e sintaxe de texto), consultas salvas, edição em massa, vínculos, OData |
| J6 | Relatórios, gráficos, dashboards, roadmap |
| J7 | Membros: convidar pessoas, responsáveis a partir dos membros |

A aba Vínculos é um placeholder até a J5; o campo de responsável existe, mas não tem seletor até a J7.
