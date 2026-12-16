[← Projects](README.md) · [English](../en/api-reference.md)

# Referência da API

## REST

Base `api/v1/projects`. Campos de rich text vão como documento de blocos numa string JSON.

| Método | Rota | Permissão | O quê |
|---|---|---|---|
| GET | `/?archived=` | projects.read | Os projetos de que o usuário participa, com o papel |
| POST | `/` | projects.create | Criar (`key`, `name`, `description`, `template`); quem cria é admin |
| GET | `/{key}` | projects.read | O projeto e o processo: níveis, tipos com estados, transições e campos, e os campos customizados |
| PUT | `/{key}` | projects.update | Renomear, mudar a descrição ou a chave (`key`; a antiga vira apelido) (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | O projeto, os itens e os arquivos (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | Os itens, em resumo (com `iterationId`) |
| POST | `/{key}/items` | items.create | Criar (`itemTypeId`, `parentId`, `stateId`, `title`, campos, `reason`, `custom`); member |
| GET | `/items/{itemKey}` | items.read | Um item (`PAN-12`), com a descrição também em texto |
| PUT | `/items/{itemKey}` | items.update | Todos os campos e a `version` com que foi carregado; 409 se desatualizado. `custom` muda só as chaves enviadas (null limpa) |
| DELETE | `/items/{itemKey}` | items.delete | Recusado (409) enquanto tiver filhos |
| GET | `/items/{itemKey}/history` | items.read | Revisões, da mais nova para a mais antiga |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | Listar, adicionar (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Editar (autor), excluir (autor ou admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | Listar, enviar (multipart `file`, até 25 MB) |
| POST | `/items/{itemKey}/attachments/from-library` | items.update | `{ libraryFileId }`: anexa um arquivo que já está na biblioteca do usuário, sem cópia |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Baixar, remover (o arquivo continua na biblioteca) |

### Processo (J2)

Em `/{key}/process`, permissão `projects.update` e papel admin no projeto. Cada mudança devolve o que mudou; o
processo inteiro se lê com `GET /{key}`.

| Método | Rota | O quê |
|---|---|---|
| POST | `/levels` | Adiciona um nível de portfólio (`name`), logo acima do nível de requisito |
| PUT | `/levels/{levelId}` | Renomeia qualquer nível |
| PUT | `/levels/order` | Ordena os níveis de portfólio (`ids`, do topo, cada um uma vez) |
| DELETE | `/levels/{levelId}` | Remove um nível de portfólio sem tipos |
| POST | `/types` | Adiciona um tipo (`backlogLevelId`, `name`, `icon`, `color`, `allowedParentTypeIds`, `descriptionTemplate`, `hiddenSystemFields`); começa com New, Active, Resolved, Closed |
| PUT | `/types/{typeId}` | Edita um tipo (os mesmos campos e `isEnabled`) |
| PUT | `/types/order` | Ordena os tipos |
| DELETE | `/types/{typeId}` | Remove um tipo sem itens; ele sai dos pais permitidos dos outros tipos |
| POST | `/types/{typeId}/states` | Adiciona um estado (`name`, `color`, `category`) |
| PUT | `/types/{typeId}/states/{stateId}` | Edita um estado |
| PUT | `/types/{typeId}/states/order` | Ordena os estados (a ordem do fluxo) |
| DELETE | `/types/{typeId}/states/{stateId}?moveTo=` | Remove um estado; os itens dele vão para `moveTo`, com histórico |
| PUT | `/types/{typeId}/transitions` | Troca as transições (`[{ fromStateId, toStateId, reasons }]`; `[]` libera qualquer mudança) |
| POST | `/fields` | Adiciona um campo customizado (`name`, `type`, `config`) |
| PUT | `/fields/{fieldId}` | Renomeia ou muda a config; o tipo nunca muda |
| PUT | `/fields/order` | Ordena os campos |
| DELETE | `/fields/{fieldId}` | Remove o campo e os valores dele em todos os itens |
| PUT | `/types/{typeId}/fields` | Troca os campos de um tipo (`[{ fieldId, isRequired, defaultValue }]`, na ordem do formulário) |

### Boards (J3)

Em `/{key}/boards`. Ler pede `projects.read` (reader); editar boards, colunas e raias, `projects.update`
(admin); mover um cartão, `items.update` (member). Cada edição devolve o board inteiro.

| Método | Rota | O quê |
|---|---|---|
| GET | `` | Os boards (o board padrão de cada nível é criado aqui se faltar) |
| POST | `` | Adiciona um board kanban (`backlogLevelId`, `name`) com colunas e raia padrão |
| GET, PUT, DELETE | `/{boardId}` | O board com a árvore de colunas, raias, cartões e `unmappedStates`; renomear e definir `cardFields`; excluir (não o padrão) |
| POST | `/{boardId}/columns` | Adiciona coluna (`parentId?`, `name`, `color?`, `wipLimit?`, `definitionOfDone?`); embaixo de uma folha, os mapeamentos dela passam para a nova |
| PUT, DELETE | `/{boardId}/columns/{columnId}` | Edita; remove com a subárvore (o board fica com ao menos uma folha) |
| POST | `/{boardId}/columns/{columnId}/move` | Move (`parentId?`, `position`), nunca para dentro da própria subárvore |
| PUT | `/{boardId}/columns/{columnId}/states` | Troca os mapeamentos de uma folha (`[{ itemTypeId, stateId }]`) |
| POST, PUT, DELETE | `/{boardId}/lanes[/{laneId}]` | Adiciona, renomeia, exclui raia (não a padrão; os cartões vão para a padrão) |
| PUT | `/{boardId}/lanes/order` | Ordena as raias |
| POST | `/{boardId}/move` | Move um cartão (`itemId`, `version`, `columnId`, `laneId?`, `reason?`); mudar de estado passa pelo fluxo e pede a `version` atual |

### Planejamento (J4)

| Método | Rota | Permissão (papel) | O quê |
|---|---|---|---|
| GET | `/{key}/backlogs/{levelId}?showCompleted=&iterationId=` | read (reader) | Os itens do nível pelo rank (`iterationId=none`: sem iteração) |
| POST | `/items/{itemKey}/rank` | items.update (member) | Põe o item depois de `afterKey` e/ou antes de `beforeKey`; sem versão, sem histórico |
| GET | `/{key}/members` | read (reader) | Os membros e seus papéis |
| GET, POST | `/{key}/iterations` | read / update (admin) | A árvore de iterações; adicionar (`parentId?`, `name`, `startDate?`, `endDate?`, `goal?`) |
| PUT, DELETE | `/{key}/iterations/{id}` | update (admin) | Editar (inclusive as folgas `daysOff` da equipe); excluir com a subárvore, limpando a iteração dos itens |
| POST | `/{key}/iterations/{id}/move` | update (admin) | Mover (`parentId?`, `position`) |
| POST | `/{key}/iterations/{id}/start`, `/close` | update (admin) | Iniciar uma sprint planejada; encerrar, levando os não concluídos para `moveTo` (ou o backlog) |
| GET | `/{key}/iterations/{id}/sprint` | read (reader) | Dias úteis, capacidade, trabalho planejado e os itens da sprint |
| PUT | `/{key}/iterations/{id}/capacity` | update (admin) | Troca as linhas de capacidade (`[{ userId, hoursPerDay, daysOff }]`) |

Itens recebem `iterationId` ao criar e editar (iteração encerrada é recusada, menos a que o item já tem);
`GET /{key}/boards/{boardId}?iterationId=` preenche o board de sprint; mover um cartão pode levar `afterItemId` /
`beforeItemId` para definir o rank.

### Consultas, vínculos, áreas, releases, massa (J5)

| Método | Rota | O quê |
|---|---|---|
| POST | `/{key}/query` | Run a query (`query` tree or `text`): columns, rows, groups, total, truncated |
| POST | `/{key}/query/parse`, `/{key}/query/format` | Text → tree; tree → text |
| GET, POST, PUT, DELETE | `/{key}/queries[/{id}]` | Saved queries (mine and shared; the owner edits, owner or admin deletes) |
| POST | `/{key}/items/bulk` | Bulk edit (`itemKeys`, `changes`, `clear`); all or nothing |
| GET, POST, DELETE | `/items/{itemKey}/links` | An item's links both ways; add (`kind`, `targetKey`); remove (`?kind=&targetKey=`) |
| GET, POST, PUT, DELETE | `/{key}/areas[/{id}]`, POST `/{key}/areas/{id}/move` | The area tree (admin edits) |
| GET, POST, PUT, DELETE | `/{key}/releases[/{id}]` | Releases (admin edits) |

Items take `areaId` and `releaseId`; `PUT /{key}/boards/{boardId}` takes `filter` and `styleRules`, and cards carry
`styleColor`. The query tree, fields, operators and text syntax are in
[ADR 0006](../../../projects/2026-12-06-projects-module/adr/0006-queries.md) and the [J5 contract](../../../projects/2026-12-06-projects-module/contracts/j5-contract.md).

### Relatórios, dashboards, roadmap (J6)

| Método | Rota | O quê |
|---|---|---|
| GET | `/{key}/reports/burndown` | Por dia de uma sprint (`iterationId`, ou `current=true`) ou até uma release (`releaseId`): restante, concluído, escopo e a linha ideal; `metric` pontos, horas ou contagem |
| GET | `/{key}/reports/velocity` | As últimas `count` sprints fechadas: planejado e concluído, e a média |
| GET | `/{key}/reports/cumulative-flow` | Por dia de `from` a `to`: itens em cada categoria; restrito por `levelId` ou `savedQueryId` |
| GET | `/{key}/reports/lead-cycle` | Itens concluídos na janela: dias de lead e de cycle, com p50/p85/p95 e média |
| GET | `/{key}/reports/trend` | Por semana: abertos, fechados e ainda em aberto (texto padrão `type = Bug`, ou uma consulta salva) |
| POST | `/{key}/reports/query-chart` | Uma consulta salva (ou `query`/`text`) como gráfico: `pie`, `bar`, `stacked-bar`, `pivot` (agrupado por `groupBy`, dividido por `splitBy`, `count` ou `sum:<campo>`) ou `trend` (o fluxo dos resultados em `flow`) |
| GET, POST, PUT, DELETE | `/{key}/dashboards[/{id}]` | Os meus e os compartilhados; o dono edita nome, compartilhamento e a lista inteira de widgets (≤ 30 numa grade de 12 colunas) |
| POST | `/{key}/dashboards/{id}/duplicate` | Uma cópia pessoal ("X (copy)") |
| GET | `/{key}/roadmap` | Os itens de um nível (`levelId`, padrão o de cima) com datas, as dependências e as releases |

Os relatórios refazem o histórico de cada item dia a dia no fuso de quem pede; um item conta como feito num estado
`completed` ([ADR 0007](../../../projects/2026-12-06-projects-module/adr/0007-reports-from-history.md), [contrato da J6](../../../projects/2026-12-06-projects-module/contracts/j6-contract.md)). Janelas vão até 366 dias. Um dashboard compartilhado só
usa consultas salvas compartilhadas.

Erros: `Projects.NotFound` (também para quem não é membro), `Projects.Forbidden` (papel insuficiente),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge`, `Items.TransitionNotAllowed`, `Items.InvalidReason`,
`Items.UnknownField`, `Items.FieldRequired`, `Items.InvalidFieldValue`, os erros `Process.*`, `Fields.*`, `Boards.*`, `Iterations.*`, `Queries.*`, `Links.*`, `Areas.*`, `Releases.*`, `Reports.*` e `Dashboards.*`
(`Process.CategoryRequired`, `Process.TypeInUse`, `Process.LevelInUse`, `Fields.NameTaken`, `Boards.ColumnNotMapped`, `Boards.DefaultBoard`…) e os erros de
validação de cada campo. Erros de validação respondem 422; conflitos, 409.

## Tools MCP

Em `Presentation/Mcp` (`ProjectTools`, `ItemTools`, `ProcessTools`, `FieldTools`, `BoardTools`, `PlanningTools`, `QueryTools`, `LinkTools`, `AreaReleaseTools`, `ReportTools`, `DashboardTools`); argumentos de texto são texto
simples, convertidos em blocos.

| Tool | O quê |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projetos; um com o processo (os ids que as tools de item e de processo usam) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Gerenciar projetos (template padrão agile; `newKey` muda a chave) |
| `projects_list_items`, `projects_get_item` | Itens de um projeto (por tipo ou pai); um item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Criar (com `parentKey`, `reason`, `custom`); atualizar só os argumentos passados (`parentKey` vazio tira o pai); excluir |
| `projects_get_item_history` | As revisões |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | A discussão |
| `projects_list_attachments`, `projects_attach_library_file`, `projects_delete_attachment` | Arquivos; o envio passa pelo endpoint REST |
| `projects_create_level`, `projects_update_level`, `projects_reorder_levels`, `projects_delete_level` | Níveis do backlog |
| `projects_create_type`, `projects_update_type`, `projects_reorder_types`, `projects_delete_type` | Tipos de item; atualizar muda só os argumentos passados |
| `projects_add_state`, `projects_update_state`, `projects_reorder_states`, `projects_delete_state` | Os estados do fluxo de um tipo |
| `projects_set_transitions` | As transições de um tipo e os motivos |
| `projects_create_field`, `projects_update_field`, `projects_reorder_fields`, `projects_delete_field` | Campos customizados |
| `projects_set_type_fields` | Os campos customizados de um tipo, obrigatório e padrão |
| `projects_list_boards`, `projects_get_board`, `projects_create_board`, `projects_update_board`, `projects_delete_board` | Boards; um com colunas, raias e cartões |
| `projects_add_column`, `projects_update_column`, `projects_move_column`, `projects_delete_column`, `projects_map_column_states` | A árvore de colunas e os estados de cada folha |
| `projects_add_lane`, `projects_update_lane`, `projects_reorder_lanes`, `projects_delete_lane` | Raias |
| `projects_move_card` | Move um cartão pela chave do item (lê a versão sozinha) |
| `projects_get_backlog`, `projects_rank_item` | O backlog de um nível; pôr um item entre vizinhos |
| `projects_list_iterations`, `projects_create_iteration`, `projects_update_iteration`, `projects_move_iteration`, `projects_delete_iteration` | A árvore de iterações |
| `projects_start_sprint`, `projects_close_sprint`, `projects_get_sprint`, `projects_set_capacity` | Tocar uma sprint; capacidade e trabalho planejado |
| `projects_run_query`, `projects_parse_query`, `projects_list_saved_queries`, `projects_run_saved_query`, `projects_save_query`, `projects_update_saved_query`, `projects_delete_saved_query` | Consultas por árvore ou texto; consultas salvas |
| `projects_bulk_edit`, `projects_list_links`, `projects_add_link`, `projects_remove_link` | Edição em massa; vínculos |
| `projects_list_areas`, `projects_create_area`, `projects_update_area`, `projects_move_area`, `projects_delete_area`, `projects_list_releases`, `projects_create_release`, `projects_update_release`, `projects_delete_release` | Áreas e releases |
| `projects_get_burndown`, `projects_get_velocity`, `projects_get_cumulative_flow`, `projects_get_lead_cycle_time`, `projects_get_trend`, `projects_run_query_chart` | Relatórios como números |
| `projects_list_dashboards`, `projects_get_dashboard`, `projects_create_dashboard`, `projects_update_dashboard`, `projects_delete_dashboard`, `projects_get_roadmap` | Dashboards (`get` devolve os números de cada widget, ou o erro dele); o roadmap |
