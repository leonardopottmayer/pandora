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

## Construído — J3 (2026-12-07)

- Boards kanban: um por nível de backlog, criado sozinho (com o projeto, com um nível ou na primeira leitura
  para projetos antigos), mais boards extras em qualquer nível.
- Colunas em árvore de qualquer profundidade (grupos e folhas), cada folha mapeando um estado por tipo de item;
  limites de WIP exibidos, definição de pronto, cor; raias manuais com uma padrão; os campos que o cartão mostra.
- Mover um cartão arrastando ou pelo menu "Mover para": pelo fluxo quando o estado muda, registrado no histórico
  quando só a coluna muda (folhas que dividem um estado).
- Mais 15 tools MCP (51 no módulo).
- Testes: unitários da árvore de colunas e do posicionamento dos cartões, de integração dos boards, do objetivo
  "Rollout" (duas folhas dividindo *Resolved*), das raias, dos papéis e das tools MCP; testes do frontend dos
  helpers e da tela do board.

## Construído — J4 (2026-12-07)

- Rank: todo item tem uma ordem fracionária; backlogs e colunas dos boards seguem ela; arrastar muda uma linha só.
- Backlogs por nível (`/projects/:key/backlog/:levelId`): na ordem do rank, concluídos ocultos por padrão, criação
  rápida, "Mover para sprint".
- Iterações em árvore (Processo › Iterações); uma iteração com datas é uma sprint, planejada → ativa → encerrada.
- Sprints (`/projects/:key/sprints/:iterationId`): o backlog da sprint com o trabalho planejado contra a capacidade,
  o quadro (o board de sprint do projeto filtrado pela sprint) e a capacidade (horas por dia, folgas do membro e da
  equipe). Encerrar leva os itens não concluídos para outra sprint ou para o backlog, com histórico.
- Mais 11 tools MCP (62 no módulo); as tools de item e de board recebem `iterationId`.
- Testes: unitários do rank e da conta de capacidade; de integração do rank, da árvore de iterações e do objetivo
  da sprint (planejar contra a capacidade, tocar no quadro, encerrar levando o que sobrou), mais as tools MCP;
  testes do frontend dos helpers de planejamento, da reordenação do backlog, do diálogo de encerrar e da
  reordenação dentro da coluna.

## Ainda não

| Etapa | O quê |
|---|---|
| J5 | Consultas (filtros e sintaxe de texto), consultas salvas, edição em massa, vínculos, OData |
| J6 | Relatórios, gráficos, dashboards, roadmap |
| J7 | Membros: convidar pessoas, responsáveis a partir dos membros |

A aba Vínculos é um placeholder até a J5; o campo de responsável existe, mas não tem seletor até a J7.

Regras de estilo e filtros dos boards, áreas e releases chegam na J5
([ADR 0004](../../../projects/2026-12-06-projects-module/adr/0004-boards-scope.md) e
[ADR 0005](../../../projects/2026-12-06-projects-module/adr/0005-planning-scope.md), em inglês).
