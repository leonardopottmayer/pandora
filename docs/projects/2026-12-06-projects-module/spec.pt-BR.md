# Módulo Projects: spec

[Resumo](README.pt-BR.md) · [English](spec.md)

> Desenhado em 2026-11-07 como plano de produto do módulo; movido para cá em 2026-12-06. Etapas J1–J7 (§11).
>
> Relacionados: [Databases](../../modules/databases/pt-BR/README.md) (tipos de campo, árvore de consulta) ·
> [Notes](../../modules/notes/README.md) (o editor) · [Channels](../../modules/channels/README.md) ·
> [Admin](../../modules/admin/pt-BR/README.md) (flags e permissões)

---

## 1. O que o módulo faz

O **Projects** é um gerenciador de trabalho no espírito do Azure Boards e do Jira. O usuário cria
**projetos** e, em cada um, planeja e acompanha **itens de trabalho** (epics, features, stories, tasks,
bugs e qualquer tipo customizado) por **backlogs**, **sprints** e **boards** cuja esteira ele monta
livremente: estados por tipo e colunas de board que se aninham em grupos e subcolunas.

```
Projeto "Pandora" (chave PAN)
 ├── Membros e papéis             (por enquanto só o criador, §7)
 ├── Processo                     tipos de item, campos, workflows, níveis do backlog — copiados de um template, editáveis
 ├── Áreas, iterações (sprints), releases
 ├── Itens de trabalho            PAN-1 Epic › PAN-4 Feature › PAN-9 Story › PAN-12 Task
 ├── Boards                       kanban por nível do backlog, o quadro da sprint — árvores de colunas
 └── Consultas salvas, dashboards
```

### O que ele não é

- **Não são as tarefas do Agenda.** As tarefas do Agenda são to-dos pessoais com lembretes. Os itens do
  Projects pertencem ao processo de um projeto, com estados, hierarquia, estimativas e boards. Uma etapa
  futura pode mostrar as datas de entrega no calendário do Agenda (§9).
- **Não é compartilhado, ainda.** Por enquanto só o criador do projeto usa, mas o modelo nasce pronto para
  membros (§7), então adicioná-los é só acréscimo.
- **Não é controle de versão nem CI.** Commits e pull requests podem se ligar a itens depois (§9); o
  Projects nunca hospeda código.

---

## 2. Nomes e coordenadas

| Item | Valor |
|---|---|
| Nome do módulo | `Projects` (UI: "Projetos" em pt-BR, "Projects" em en) |
| Projetos do backend | `Pottmayer.Pandora.Modules.Projects.{Abstractions,Contracts,Domain,Application,Infrastructure,Persistence,Presentation}` |
| Schema PostgreSQL | `projects` |
| Prefixo de tabela | `prjXXX_`, PK `uuid_generate_v7()` |
| Seção de options | `Pandora:Projects` |
| Base da API | `/api/v{version}/projects`, JWT |
| Frontend | `client-web/src/modules/projects` (rotas no §8.6) |
| Migrations | `migrations/migrations/projects/` |
| Chave do item | `<CHAVE DO PROJETO>-<número>` (`PAN-123`), número por projeto, nunca reutilizado |

---

## 3. Princípios

1. **O processo é dado.** Tipos de item, campos, estados, transições, níveis do backlog e colunas de board
   são linhas que o usuário edita, não código. Os templates só fazem a carga inicial.
2. **Estados têm categorias.** Todo estado pertence a uma categoria fixa (`proposed`, `in-progress`,
   `resolved`, `completed`, `removed`). Relatórios, burndown, "itens abertos" e automações leem as
   categorias, então funcionam com qualquer workflow que o usuário invente.
3. **Colunas não são estados.** As colunas do board formam uma árvore; as folhas são ligadas a estados,
   várias folhas podem compartilhar um estado, e o lugar de cada item num board é guardado por board (§6).
4. **O acesso passa pela associação.** Nenhum código checa "é o dono do projeto". Toda checagem pergunta
   ao `IProjectAccess` o papel do usuário no projeto (§7).
5. **Pessoas são ids explícitos.** Responsável, relator, autor do comentário, autor de cada entrada do
   histórico: sempre um id de usuário, nunca "o usuário atual" implícito.
6. **Tudo deixa rastro.** Toda mudança num item é uma entrada de histórico com campo, valor antigo, valor
   novo, quem e quando.
7. **Peças compartilhadas.** Os campos customizados usam o mesmo motor de tipos de campo do
   [Databases](../../modules/databases/pt-BR/README.md) (`IFieldType`), e as consultas a mesma árvore de consulta.
   O módulo construído primeiro extrai o motor para um projeto compartilhado; o segundo reaproveita.

---

## 4. Processo

### 4.1 Templates

Um projeto é criado a partir de um template e ganha sua própria **cópia**: mudar um projeto nunca muda
outro.

| Template | Níveis do backlog e tipos | Estados por tipo |
|---|---|---|
| **Básico** | Epics: Epic · Issues: Issue · Tasks: Task | To Do → Doing → Done |
| **Ágil** | Epics: Epic · Features: Feature · Stories: User Story, Bug · Tasks: Task | New → Active → Resolved → Closed (+ Removed) |
| **Scrum** | Epics: Epic · Features: Feature · Backlog items: Product Backlog Item, Bug · Tasks: Task, Impediment | New → Approved → Committed → Done (+ Removed) |

Os templates vêm no código como definições de carga; eles também criam os boards padrão e suas colunas (§6).

### 4.2 Tipos de item

Cada tipo tem: nome, ícone, cor, o nível do backlog a que pertence, os tipos permitidos como pai, os
campos e o layout do formulário, o workflow, um template de descrição opcional (por exemplo, um bug com
"Passos / Esperado / Obtido") e uma marcação de habilitado. Desabilitar um tipo o esconde na criação sem
mexer nos itens existentes.

### 4.3 Níveis do backlog

Os níveis ordenam a hierarquia: níveis de **portfólio** (Epics, Features — quantos o usuário quiser), um
nível de **requisito** (Stories, PBIs, Bugs) e um nível de **task**. O quadro da sprint trabalha no nível
de task abaixo do nível de requisito; cada um dos outros níveis ganha um backlog e um board kanban.

### 4.4 Workflows

Por tipo:

- **Estados:** nome, cor, categoria (§3), ordem. Cada categoria de `proposed` a `completed` precisa de pelo
  menos um estado; `removed` é opcional.
- **Transições:** opcionais. Sem nenhuma, qualquer estado vai para qualquer estado; com algumas, só elas
  valem.
- **Motivos:** uma lista opcional por transição ("Closed → Duplicado", "Active → Reaberto").

Remover um estado pede um estado de destino; os itens nele vão para lá, com uma entrada no histórico.

### 4.5 Campos

**Campos de sistema** são colunas do item (§8.1): título, descrição, critérios de aceite, estado, motivo,
prioridade, severidade, responsável, relator, área, iteração, release, pai, tags, data de início, data de
entrega, data alvo, story points, esforço, trabalho original/restante/concluído, passos para reproduzir,
ambiente, checklist. Um tipo pode esconder os que não usa.

**Campos customizados** são definidos uma vez por projeto e adicionados aos tipos que os usam, cada um com
obrigatoriedade e valor padrão. Os valores vivem no `custom jsonb` do item, chaveados pelo id do campo. Os
tipos vêm do motor de campos compartilhado: texto, texto longo, número, decimal, data, data e hora,
booleano, escolha única e múltipla, URL, usuário (qualquer membro do projeto).

Listas que o usuário edita por projeto: prioridades, severidades, tags.

### 4.6 Rich text

Descrição, critérios de aceite, passos para reproduzir e comentários usam o editor do
[Notes](../../modules/notes/README.md) e o formato de armazenamento dele. Os critérios de aceite também podem ser
um checklist.

---

## 5. Planejamento

### 5.1 Backlogs

- Um backlog por nível, como lista ou como árvore (o nível com seus filhos).
- Ordenado por um **rank fracionário** (uma string entre os vizinhos, no estilo LexoRank): arrastar um item
  atualiza uma linha. O mesmo rank ordena os cards dentro de uma coluna do board.
- Criação rápida inline, seleção múltipla com ações em lote (§8.4), filtros e "mostrar concluídos"
  desligado por padrão.

### 5.2 Iterações e sprints

- As iterações formam uma árvore (`2026 › T4 › Sprint 23`); as iterações-folha com início e fim são
  sprints.
- Uma sprint tem meta e estado (`planned`, `active`, `closed`).
- **Capacidade:** horas por dia e folgas por membro, mais as folgas do projeto. O backlog da sprint mostra o
  trabalho planejado (trabalho restante, ou pontos) contra a capacidade.
- **Fechar uma sprint:** os itens fora da categoria `completed` vão para a próxima sprint ou voltam ao
  backlog, à escolha do usuário; a mudança entra no histórico de cada item.

### 5.3 Áreas e releases

As áreas formam uma árvore (`Backend › Identity`). Releases têm nome, data alvo e estado; os itens se
ligam a uma release.

---

## 6. Boards

### 6.1 A árvore de colunas

As colunas de um board são uma árvore **sem limite** de profundidade ou largura: um grupo pode ter quinze
colunas, e uma coluna pode ficar dentro de uma coluna dentro de outra coluna. O usuário cria, renomeia,
aninha, reordena e remove à vontade; a tela desenha todos os níveis.

```
| Backlog | Dev                  | Rollout                                          | Done |
|         | Fazendo  | Code rev. | Liberação em produção | Acompanhamento pós lib.  |      |
```

- **Nós de grupo** são só cabeçalho. Eles contêm colunas filhas e podem ter um limite de WIP que conta
  todos os cards abaixo deles.
- **Colunas-folha** recebem cards. Cada uma tem nome, cor, limite de WIP opcional e uma "definição de
  pronto" opcional mostrada no hover.
- Cada folha é ligada a **um estado por tipo de item** mostrado no board ("Liberação em produção" = User
  Story em *Resolved*, Bug em *Resolved*). Várias folhas podem ser ligadas ao mesmo estado.

### 6.2 Onde o card fica

A folha do item num board é guardada por board (`prj020`):

- **Mover um card** para uma folha muda o estado do item para o estado ligado àquela folha para o tipo
  dele; se o estado é o mesmo (duas folhas compartilhando), só muda a posição no board. As duas coisas
  entram no histórico.
- **Estado mudado em outro lugar** (o formulário, uma edição em lote, o Assistant, uma automação): em todos
  os boards, o card vai para a primeira folha, na ordem das colunas, ligada ao novo estado.
- **Validação ao salvar:** todo estado de todo tipo do board precisa estar ligado a pelo menos uma folha,
  para nenhum card se perder.
- Transições que o workflow proíbe fazem a coluna de destino recusar o card.

### 6.3 Raias, cards e estilos

- **Raias:** uma lista por board com uma raia padrão; a raia do card é guardada junto com a posição. As
  raias também podem vir de um campo (prioridade, responsável) em vez de serem manuais.
- **Configuração do card:** quais campos aparecem (id, responsável, tags, pontos, trabalho restante,
  progresso dos filhos, data de entrega) por tipo.
- **Regras de estilo:** condição (a árvore de consulta, §8.3) → cor do card ou da tag. "Severidade =
  Crítica → vermelho".

### 6.4 Tipos de board

| Tipo | Mostra | Criado |
|---|---|---|
| `kanban` | Os itens de um nível do backlog, opcionalmente restritos por um filtro | Um por nível junto com o projeto, mais quantos boards extras o usuário quiser |
| `sprint` | Os filhos de nível task dos itens da sprint selecionada, uma linha por pai | Um por projeto; o mesmo motor de colunas, com a árvore própria |

Os dois tipos compartilham o motor do §6.1–§6.3, então o quadro da sprint é tão customizável quanto o
kanban.

---

## 7. Acesso: um usuário agora, membros depois

- **`prj002_member`** existe desde a primeira etapa. Criar um projeto adiciona o criador como `admin`; por
  enquanto é a única linha.
- **Papéis:** `admin` (processo, boards, membros, tudo), `member` (itens, comentários, sprints), `reader`
  (só leitura). No começo só o `admin` é usado.
- **Um único ponto de checagem:** `IProjectAccess.RequireAsync(projectId, role)` em todo handler. As
  listas filtram por "projetos dos quais sou membro", nunca por uma coluna de criador.
- **Em cima do Admin:** as permissões globais (§8.5) dizem o que o usuário pode fazer no módulo; o papel no
  projeto diz o que ele pode fazer naquele projeto.
- **Concorrência desde o início:** os itens têm versão; uma atualização desatualizada recebe 409 e o
  cliente recarrega. Barato com um usuário, necessário com vários.
- **Depois, só acréscimo:** tela de membros e convites, os papéis `member` e `reader` na UI, @menções,
  observadores, notificações para outras pessoas.

---

## 8. Pandora: o módulo Projects

### 8.1 Modelo de dados

| Tabela | O que guarda | Colunas principais |
|---|---|---|
| `prj001_project` | Um projeto | `id`, `key` (única), `name`, `description`, `template`, `item_sequence`, `created_by`, `archived_at`, timestamps |
| `prj002_member` | Associação | `project_id`, `user_id`, `role`, `added_at`; PK nas duas primeiras |
| `prj003_backlog_level` | Um nível do backlog | `id`, `project_id`, `name`, `kind` (`portfolio`/`requirement`/`task`), `position` |
| `prj004_item_type` | Um tipo de item | `id`, `project_id`, `backlog_level_id`, `name`, `icon`, `color`, `allowed_parent_type_ids uuid[]`, `form_layout jsonb`, `description_template`, `hidden_system_fields text[]`, `is_enabled`, `position` |
| `prj005_state` | Um estado do workflow | `id`, `item_type_id`, `name`, `color`, `category`, `position` |
| `prj006_transition` | Uma transição permitida | `from_state_id`, `to_state_id`, `reasons text[]` |
| `prj007_field` | Um campo customizado | `id`, `project_id`, `name`, `type`, `config jsonb` |
| `prj008_item_type_field` | Um campo num tipo | `item_type_id`, `field_id`, `is_required`, `default_value jsonb` |
| `prj009_area` | Uma área | `id`, `project_id`, `parent_id`, `name`, `position` |
| `prj010_iteration` | Uma iteração ou sprint | `id`, `project_id`, `parent_id`, `name`, `start_date`, `end_date`, `goal`, `state`, `position` |
| `prj011_release` | Uma release | `id`, `project_id`, `name`, `target_date`, `state`, `description` |
| `prj012_item` | Um item de trabalho | `id`, `project_id`, `number`, `item_type_id`, `parent_id`, `title`, `description`, `acceptance_criteria`, `steps_to_reproduce`, `environment`, `state_id`, `reason`, `priority`, `severity`, `assignee_id`, `reporter_id`, `area_id`, `iteration_id`, `release_id`, `rank`, `story_points`, `effort`, `original_work`, `remaining_work`, `completed_work`, `start_date`, `due_date`, `target_date`, `tags text[]`, `checklist jsonb`, `custom jsonb`, `version`, `created_by`, `state_changed_at`, `closed_at`, timestamps |
| `prj013_item_link` | Um vínculo entre itens | `from_item_id`, `to_item_id`, `kind` (`related`, `blocks`, `duplicates`, `predecessor`), `created_by`, `created_at` |
| `prj014_comment` | Um comentário | `id`, `item_id`, `author_id`, `body`, `created_at`, `edited_at`, `deleted_at` |
| `prj015_item_history` | Uma revisão | `id`, `item_id`, `changed_by`, `changed_at`, `changes jsonb` (`[{ field, old, new }]`) |
| `prj016_board` | Um board | `id`, `project_id`, `kind`, `name`, `backlog_level_id`, `filter jsonb`, `card_settings jsonb`, `style_rules jsonb`, `lane_field`, `position` |
| `prj017_board_column` | Um nó de coluna | `id`, `board_id`, `parent_id`, `name`, `color`, `wip_limit`, `definition_of_done`, `position` |
| `prj018_board_column_state` | O estado de uma folha por tipo | `column_id`, `item_type_id`, `state_id`; PK nas duas primeiras |
| `prj019_board_lane` | Uma raia manual | `id`, `board_id`, `name`, `is_default`, `position` |
| `prj020_board_item` | O lugar de um card | `board_id`, `item_id`, `column_id`, `lane_id`; PK nas duas primeiras |
| `prj021_capacity` | Capacidade da sprint | `iteration_id`, `user_id`, `hours_per_day`, `days_off date[]` |
| `prj022_saved_query` | Uma consulta salva | `id`, `project_id`, `owner_id`, `name`, `query jsonb`, `is_shared` |

Único em `prj012 (project_id, number)`. O próximo número sai de `prj001.item_sequence` num
`UPDATE ... RETURNING`, então duas criações nunca pegam o mesmo. Itens removidos ficam (categoria
`removed`); a exclusão definitiva é uma ação de admin.

| `prj023_attachment` | Um arquivo num item ou num comentário | `id`, `item_id`, `comment_id` (opcional), `file_name`, `content_type`, `size`, `uploaded_by`, `created_at`, `deleted_at` |
| `prj024_file_blob` | Os bytes do `prj023` | `attachment_id`, `content bytea`; a mesma separação do `fin017`/`fin018` do Finances |

Tabelas para depois: reações a comentários, observadores, dashboards e widgets, apontamento de
horas, regras de automação, templates de item.

### 8.2 Campos customizados

O `custom jsonb` do item é chaveado pelo id do campo, como o `data` de um registro do Databases. Renomear
um campo mexe em uma linha; excluir um tira a chave dele dos itens do projeto. Validação, operadores de
filtro, expressões SQL, import e export vêm do `IFieldType` de cada campo.

### 8.3 Consultas

- Filtros, ordenações e colunas são uma árvore de consulta (o formato do Databases), sobre campos de
  sistema, campos customizados e alguns calculados (`@me`, `@current-sprint`, `@today`, "tem filhos",
  "o pai é").
- Operadores por tipo de campo: igual, diferente, em, não em, contém, começa com, maior/menor que, entre,
  vazio, já foi (pelo histórico), mudou desde; grupos `e`/`ou` aninhados à vontade.
- Sobre itens e suas relações: "o pai é", "tem filhos que atendem", "ligado por bloqueia a".
- **Resultado:** colunas escolhidas, ordenação por vários campos, agrupamento por um campo com contagens
  e somas, lista simples ou árvore, exportação em CSV.
- **Consultas salvas:** pessoais ou compartilhadas no projeto; usáveis como filtro de board, widget de
  dashboard ou gráfico.
- **Sintaxe de texto:** `type = Bug and state in category in-progress and assignee = @me`, convertida na
  mesma árvore de consulta. O montador de filtros da tela e a caixa de texto editam a mesma consulta, nos
  dois sentidos.
- **A mesma consulta em todo lugar:** a tela, `POST /{key}/query` (árvore ou texto), uma tool MCP e os
  conjuntos OData do módulo (§8.7) rodam a consulta com as mesmas regras.

### 8.4 Edição em lote

De um backlog, um board ou uma consulta, vários itens de uma vez: estado, responsável, iteração, área,
release, prioridade, tags, pai, um campo customizado. Cada item ganha a própria entrada no histórico.

### 8.5 Flags e permissões

Declaradas em `Projects.Abstractions` como constantes (`ProjectsFeatures`, `ProjectsPermissions`):

| Tipo | Chave | Protege |
|---|---|---|
| Feature | `projects` | O módulo inteiro |
| Permissão | `projects.projects.{read,create,update,delete}` | Projetos e suas configurações (processo, boards, áreas, iterações) |
| Permissão | `projects.items.{read,create,update,delete}` | Itens, vínculos, comentários |

O papel padrão `user` recebe todas. Dentro de um projeto, quem decide é o papel do §7.

### 8.6 API e frontend (esboço)

| Área | API (sob `/projects`) | Tela |
|---|---|---|
| Projetos | `GET/POST /`, `GET/PUT/DELETE /{key}` | `projects` — lista; `projects/:key` — resumo |
| Processo | `/{key}/process/types`, `/states`, `/transitions`, `/fields`, `/levels` | `projects/:key/settings/process` — tipos, campos, editor de workflow |
| Itens | `POST /{key}/items`, `GET/PATCH/DELETE /items/{itemKey}`, `/items/{itemKey}/comments`, `/attachments`, `/links`, `/history` | `projects/:key/items/:itemKey` — formulário completo; um drawer de qualquer lugar |
| Backlogs | `GET /{key}/backlogs/{levelId}`, `POST /items/{itemKey}/rank` | `projects/:key/backlog/:level` |
| Sprints | `/{key}/iterations`, `/iterations/{id}/capacity`, `POST /iterations/{id}/close` | `projects/:key/sprints/:iterationId` — backlog, board, capacidade |
| Boards | `/{key}/boards`, `/boards/{id}/columns`, `/lanes`, `POST /boards/{id}/move` | `projects/:key/boards/:boardId`, configurações do board |
| Consultas | `POST /{key}/query`, `/{key}/queries` | `projects/:key/queries` |
| Lote | `POST /{key}/items/bulk` | A partir das listas e dos boards |
| Relatórios | `/{key}/reports/*`, `/{key}/dashboards` | `projects/:key/reports`, `projects/:key/dashboards/:id` |

A tela do item tem abas: **Detalhes** (o formulário), **Discussão** (comentários no editor do Notes),
**Anexos**, **Vínculos**, **Histórico** (cada mudança, da mais nova para a mais antiga, com filtro por
campo).

### 8.7 MCP e OData

**Tudo no módulo é acessível pelo MCP**, para um agente tocar um projeto sem a tela. Cada etapa entrega
as tools do que construiu, com as mesmas permissões e papéis no projeto:

| Etapa | Tools |
|---|---|
| J1 | listar/ler/criar/editar/arquivar projetos; criar, ler, editar, mudar de pai e excluir itens; comentar; listar e remover anexos (o upload vai pelo endpoint REST, como a skill da P5 ensina); ler o histórico |
| J2 | ler e editar o processo: níveis, tipos, pais permitidos, estados, transições, campos customizados |
| J3 | listar boards e a árvore de colunas; criar, renomear, aninhar, reordenar e excluir colunas e raias; ligar colunas a estados; mover um card |
| J4 | backlogs e rank; criar, iniciar e fechar sprints; capacidade |
| J5 | rodar uma consulta (árvore ou texto), consultas salvas, edição em lote, vínculos |
| J6 | ler qualquer relatório como números; listar dashboards |

**OData** (só leitura, [projeto OData](../2026-12-06-odata/README.pt-BR.md)): Projects, Items (campos de
sistema e os customizados como propriedades), Comments, Attachments (bytes só pelo `$value`), History,
Links, Iterations, Areas, Releases, Boards, Columns, consultas salvas; cada conjunto exige a permissão de
leitura correspondente. Entregue na J5, ou junto do projeto OData se ele vier depois.

### 8.8 Relatórios e gráficos

| Relatório | Mostra |
|---|---|
| Burndown / burnup | Trabalho restante e concluído (pontos ou horas) por dia de uma sprint ou release, com a linha ideal |
| Velocidade | Pontos ou itens concluídos por sprint, nas últimas N sprints |
| Fluxo cumulativo | Itens por categoria de estado (ou por coluna do board) por dia |
| Lead time e cycle time | Dias de criado a concluído, e do primeiro "em andamento" a concluído, por item e em percentis |
| Tendência de bugs | Abertos × fechados por semana |
| Gráficos de consulta | Qualquer consulta salva como pizza, barras, barras empilhadas ou tabela dinâmica agrupada por qualquer campo, ou como tendência no tempo (pelo histórico) |

Os relatórios leem as categorias de estado e o histórico, então funcionam com qualquer workflow.
**Dashboards** são uma grade de widgets por projeto: qualquer relatório, um gráfico de consulta, uma
contagem, uma lista. **Roadmap:** linha do tempo dos itens de portfólio com datas, dependências e
releases.

---

## 9. Pontos de extensão e features futuras

| Ponto | O que permite |
|---|---|
| Motor de campos (`IFieldType`) | Novos tipos de campo customizado, compartilhados com o Databases |
| Árvore de consulta | Widgets de dashboard, regras de estilo, condições de automação, filtros de board |
| Categorias de estado | Relatórios e automações que funcionam com qualquer workflow |
| Tipos de board | Mais layouts sobre o mesmo motor de colunas |
| Eventos de integração | `WorkItemCreated/Changed` pelo outbox, quando houver um consumidor |

Planejados para depois, cada um com seu plano:

- **Colaboração:** membros e convites, @menções, reações, observadores, notificações pelo Channels
  (atribuído, mencionado, item observado mudou, sprint começa/termina).
- **Produtividade:** templates de item, atalhos de teclado, apontamento de horas, regras de automação
  ("quando todos os filhos estiverem concluídos, resolver o pai").
- **Integrações:** o Assistant ("cria um bug no PAN: login falha com MFA"), datas de entrega e sprints no
  calendário do Agenda, wiki do projeto e vínculo item ↔ página no Notes, GitHub (um `PAN-123` num commit
  ou PR cria o vínculo; um PR mergeado pode mover o estado), import e export CSV/Excel, import de CSV do
  Jira e do Azure.

---

## 10. Decisões

| # | Decisão | Escolhida | Em vez de |
|---|---|---|---|
| 1 | Usuários | Um usuário agora, o modelo de associação desde o início | Membros agora; modelo só de dono refatorado depois |
| 2 | Processo | Template copiado para cada projeto, editável nele | Processos globais herdados; tipos fixos |
| 3 | Campos customizados | Campos de sistema como colunas, customizados em `jsonb` pelo id do campo, motor de campos compartilhado com o Databases | Tudo em `jsonb` |
| 4 | Ordem | Rank fracionário em string | Posições inteiras |
| 5 | Rich text | O editor do Notes | Markdown em textarea |
| 6 | Colunas e estados | Árvore de colunas; folhas ligadas a estados; lugar guardado por board | Coluna = estado; colunas independentes dos estados |
| 7 | Nome | `Projects` | `Work`; `Boards` |
| 8 | Agentes | Cada etapa entrega as suas tools MCP | Uma etapa de MCP no fim |
| 9 | Anexos | Junto dos itens na J1 | Numa etapa futura de colaboração |
| 10 | Árvore de colunas | Sem limite de profundidade ou largura | Três níveis na tela |
| 11 | Consulta em texto | Na J5, sobre a mesma árvore de consulta | Depois |

---

## 11. Entrega

| Etapa | Entrega | Pronto quando |
|---|---|---|
| **J1** | Projetos, chave e numeração, associação com o criador, templates, itens com campos de sistema, hierarquia, comentários, anexos, histórico, as abas do item (§8.6) | Um projeto do template Ágil tem uma árvore epic › feature › story › task com comentários e o histórico de cada mudança |
| **J2** | Workflows (estados, categorias, transições, motivos), o editor de processo (tipos, campos customizados, níveis do backlog, layout do formulário) | Um tipo customizado "Spike" com estados próprios e dois campos customizados é criado e usado |
| **J3** | O motor de boards (árvore de colunas, ligação com estados, WIP, raias, cards, estilos), kanban por nível e boards extras | O board "Rollout › Liberação em produção / Acompanhamento pós liberação" funciona, as duas compartilhando *Resolved* |
| **J4** | Backlogs com rank, iterações e sprints, capacidade, o quadro da sprint com colunas próprias, fechamento da sprint | Uma sprint é planejada contra a capacidade, tocada no board dela e fechada, movendo o que sobrou |
| **J5** | Consultas (§8.3): montador de filtros, sintaxe de texto, consultas salvas, agrupamento, CSV; edição em lote; vínculos; conjuntos OData | "Meus bugs abertos na sprint atual" fica salva, escrita em texto, roda pelo MCP e pelo OData com o mesmo resultado e é movida em lote para a próxima sprint |
| **J6** | Relatórios (§8.8), dashboards, roadmap | O burndown da sprint e a velocidade das últimas sprints aparecem num dashboard; um gráfico feito de uma consulta salva se atualiza quando os itens mudam |
| **J7+** | Membros e o resto do §9 | Uma de cada vez, cada uma com seu plano |

Toda etapa da J1 à J6 também entrega as suas tools MCP (§8.7), testadas como as outras tools MCP do
módulo; uma etapa não está pronta enquanto um agente não consegue fazer pelo MCP o que a tela faz.
