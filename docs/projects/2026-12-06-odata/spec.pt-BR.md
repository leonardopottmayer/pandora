# OData (P3): spec

[Resumo](README.pt-BR.md) · [English](spec.md)

## 1. Objetivo

Todos os dados do usuário no Pandora legíveis por OData, para dois públicos:

- **Relatórios**: Excel e Power BI conectam com uma chave de API e montam os próprios painéis (gastos
  por categoria ao longo dos anos, metas, tarefas concluídas por mês).
- **Consultas livres**: agentes e scripts filtram, escolhem campos e juntam dados (`$filter`, `$select`,
  `$orderby`, `$expand`) sem uma tool ou endpoint por pergunta.

Só leitura. Escrita continua na API REST e no MCP, onde estão as regras. P3 da trilha MCP.

## 2. Escopo

Dentro: todo módulo com dados do usuário, exceto os de baixo, em conjuntos só de leitura com formato
para leitura (registros achatados com nomes legíveis), nunca as tabelas cruas.

Fora:

- **Segredos, nunca expostos**: as credenciais das contas conectadas (tokens OAuth criptografados,
  senhas IMAP), os tokens de vínculo do Telegram, o estado do OAuth, qualquer hash.
- **Tabelas técnicas**: o outbox, o controle de disparos (`agd006x`, `agd008`), a deduplicação de
  updates recebidos (`chn004`), caches de renderização (`nte009`, `nte014`).
- **Identity, Admin e Assistant**: não são dados do usuário nesse sentido (contas, permissões, chat).
  Arquivos: adiado, como no MCP.
- **Ligações entre módulos**: cada módulo expõe só os próprios conjuntos; cruzar módulos é papel do
  relatório.
- **Escrita**, eventos recorrentes expandidos em ocorrências, e a atualização agendada do Power BI
  Service (depende da [exposição à internet](../2026-12-06-internet-exposure/README.pt-BR.md), pausada).

## 3. Decisões

| Assunto | Decisão |
|---|---|
| Onde | Dentro do backend atual, em `/api/odata/{módulo}` (por exemplo `/api/odata/finances/Transactions`). A regra de `/api` do nginx e do Vite já cobre. |
| Biblioteca | `Microsoft.AspNetCore.OData` sobre o `IQueryable` que cada módulo monta a partir do `IRelationalRepository.Queryable()` do Tars, projetado para os registros de leitura; o EF transforma a consulta em SQL. |
| Permissão por conjunto | Cada conjunto exige a permissão de leitura que já existe para aquele assunto (a mesma do `GET` REST e da tool `list_` do MCP). Sem permissão por tabela: um conjunto é um assunto. |
| `$expand` | Juntar outro conjunto exige também a permissão de leitura dele; faltando, é erro (403 com a permissão), nunca uma navegação vazia em silêncio. |
| Usar o OData | Permissão nova `identity.odata.read`, no papel padrão. O Admin nega para um usuário ou papel com o "negar por ação" que já existe. Uma chave só usa o OData se tiver a permissão (chaves que acompanham o dono herdam do dono). |
| Interruptor | Uma flag global do Admin desliga o OData para todos. |
| Como a chave chega | Header `X-Api-Key` em tudo; **Basic com a chave como senha** (qualquer usuário) aceito só em `/api/odata`, para a tela padrão de OData do Excel e do Power BI. Chave na URL é recusada. |
| Limites | No máximo 1.000 linhas por página com link para a próxima (o Power BI segue), `$expand` com no máximo 2 níveis, 30 s por consulta; tudo configurável. |
| Conteúdo binário | Bytes de anexos e mídias só como recurso de mídia (`/Attachments({id})/$value`), nunca dentro de uma listagem. |
| Tars | Pacote novo `Pottmayer.Tars.Web.OData`: ligação da biblioteca com os limites como padrão seguro e a checagem de permissão do `$expand`. A opção Basic com chave entra no esquema de chave de API que o Tars já tem, ligada por caminho. |

## 4. Conjuntos

Nomes no plural em PascalCase. Todo conjunto é filtrado pelo usuário (`UserId`) antes de qualquer
opção de consulta. Cada etapa confere a lista contra as tabelas e tools do módulo e registra mudanças no
README.

### Finances (piloto)

| Conjunto | Permissão | Observações |
|---|---|---|
| Accounts | `finances.accounts.read` | |
| Cards, CardNumbers | `finances.cards.read` | Números de cartão são só os 4 últimos dígitos. |
| Statements | `finances.statements.read` | |
| Transactions | `finances.transactions.read` | Conta, categoria e número do cartão por nome e id; número e total da parcela; tags como coleção. |
| InstallmentPlans | `finances.transactions.read` | |
| PendingTransactions | `finances.pending.read` | A caixa de entrada. |
| Recurrences | `finances.recurrences.read` | |
| Categories, Tags | `finances.categories.read`, `finances.tags.read` | Categorias do sistema e do usuário num conjunto só, com a marca `system`. |
| Budgets | `finances.budgets.read` | |
| AssetClasses, Assets, Positions, PositionMovements, PositionValuations | `finances.investments.read` | |
| Attachments | `finances.attachments.read` | Metadados; bytes pelo `$value`. |
| ImportFiles, ImportRows, ImportLayouts | `finances.imports.read` | |
| ChartViews | `finances.analytics.read` | |
| AuditEvents | `finances.audit.read` | |

### Goals

| Conjunto | Permissão |
|---|---|
| Goals (com a meta vigente), GoalTargets | `goals.goals.read` |
| Entries | `goals.entries.read` |

### Agenda

| Conjunto | Permissão | Observações |
|---|---|---|
| Calendars, CalendarBindings, SyncConflicts | `agenda.calendars.read` | Estado da sincronização com o Google, sem credenciais. |
| Events, EventOverrides, EventLinks | `agenda.events.read` | Eventos recorrentes como série mais as exceções. |
| Reminders | `agenda.reminders.read` | |
| TaskLists, TaskListBindings | `agenda.lists.read` | |
| Tasks, TaskLinks | `agenda.tasks.read` | |
| Alerts | `agenda.alerts.read` | |
| Preferences | `agenda.preferences.read` | |

### Notes

| Conjunto | Permissão | Observações |
|---|---|---|
| Spaces | `notes.spaces.read` | |
| Folders | `notes.folders.read` | |
| Pages | `notes.pages.read` | Metadados mais o conteúdo em texto puro e o JSON dos blocos. |
| PageVersions, PageLinks, PageComments, DailyNotes, Captures | `notes.pages.read` | |
| Tags, PageTags | `notes.tags.read` | |
| MediaFolders, Media, PageMedia | `notes.media.read` | Bytes pelo `$value`. |
| Preferences | `notes.preferences.read` | |

### Communications

| Conjunto | Permissão | Observações |
|---|---|---|
| Mailboxes | `communications.mailboxes.read` | Sem credenciais. |
| Labels, MessageLabels | `communications.labels.read` | |
| Messages | `communications.messages.read` | Cabeçalhos, mais o corpo em texto e HTML. |
| Rules | `communications.rules.read` | |

### Channels

| Conjunto | Permissão | Observações |
|---|---|---|
| Channels | `channels.channels.read` | Sem tokens de vínculo. |
| Notifications, Interactions, NotificationPreferences, Settings | `channels.notifications.read` | |

### Integrations

| Conjunto | Permissão | Observações |
|---|---|---|
| Accounts | `integrations.accounts.read` | Provedor, rótulo, status, escopos, datas; nunca credenciais. |
| Events | `integrations.accounts.read` | O log de eventos das integrações. |

## 5. Formato de um módulo

Cada módulo acrescenta, na sua Presentation, os controllers OData e um `Add<Módulo>OData()` que registra
os conjuntos no modelo EDM do módulo, como o `Add<Módulo>McpTools()`. Os registros de leitura ficam no
módulo; a consulta que monta cada conjunto passa pelos repositórios do próprio módulo. Um módulo nunca lê
tabelas de outro.

Um teste de cobertura lista todo módulo com OData e confere que cada conjunto declara uma permissão de
leitura.

## 6. Etapas

| Etapa | O quê | Pronta quando |
|---|---|---|
| O0 | Tars: `Pottmayer.Tars.Web.OData` (limites, checagem do `$expand`) e Basic com chave no esquema de chave; release | Testes do tars passando; versão publicada |
| O1 | Infra no Pandora (permissão `identity.odata.read`, flag, rotas, Basic em `/api/odata`, teste de cobertura) e Finances | Testes de integração: permissão do conjunto, permissão do `$expand`, limites, Basic, flag desligada, chave sem `identity.odata.read`. Excel e Power BI Desktop lendo Transactions na rede de casa |
| O2 | Goals | Testes de integração por conjunto |
| O3 | Agenda | Idem |
| O4 | Notes | Idem, mais um `$value` de mídia |
| O5 | Communications | Idem |
| O6 | Channels e Integrations | Idem, mais um teste de que nenhuma coluna secreta aparece no metadata |
| O7 | Projects (as consultas dele, [ADR 0006](../2026-12-06-projects-module/adr/0006-queries.md)) e Whiteboards (quadros, e os itens lidos do documento de cada quadro como linhas planas: quadro, tipo, forma, texto puro, posição) | Testes de integração por conjunto; o Claude Code desenha um diagrama num quadro no staging e o lê de volta pelo OData |
| O8 | Docs estáveis | Ver §8 |

## 7. Testes

- Testes de integração por HTTP com chaves reais, como no MCP: um por regra (permissão, expand, limites,
  Basic só em `/api/odata`, chave na URL recusada, flag, a negação de `identity.odata.read`).
- O `$metadata` é conferido contra colunas secretas (O6).
- Excel e Power BI Desktop à mão na O1; o resultado fica registrado no README.

## 8. Docs estáveis a atualizar

- Doc de arquitetura nova `docs/architecture/{en,pt-BR}/odata.md`: o que é exposto, permissões, limites,
  como conectar Excel e Power BI.
- [Chaves de API](../../modules/identity/pt-BR/api-keys.md): `identity.odata.read`, Basic em
  `/api/odata`.
- [Como o Pandora se liga ao Tars](../../architecture/pt-BR/tars-wiring.md): o pacote novo.
- [Índice da documentação](../../README.md) e as docs de cada módulo onde listam as superfícies.
- O README deste projeto e o [índice de projetos](../README.pt-BR.md).
