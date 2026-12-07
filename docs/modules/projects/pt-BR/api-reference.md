[← Projects](README.md) · [English](../en/api-reference.md)

# Referência da API

## REST

Base `api/v1/projects`. Campos de rich text vão como documento de blocos numa string JSON.

| Método | Rota | Permissão | O quê |
|---|---|---|---|
| GET | `/?archived=` | projects.read | Os projetos de que o usuário participa, com o papel |
| POST | `/` | projects.create | Criar (`key`, `name`, `description`, `template`); quem cria é admin |
| GET | `/{key}` | projects.read | O projeto e o processo: níveis, tipos com estados, transições e campos, e os campos customizados |
| PUT | `/{key}` | projects.update | Renomear, mudar a descrição (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | O projeto, os itens e os arquivos (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | Os itens, em resumo |
| POST | `/{key}/items` | items.create | Criar (`itemTypeId`, `parentId`, `stateId`, `title`, campos, `reason`, `custom`); member |
| GET | `/items/{itemKey}` | items.read | Um item (`PAN-12`), com a descrição também em texto |
| PUT | `/items/{itemKey}` | items.update | Todos os campos e a `version` com que foi carregado; 409 se desatualizado. `custom` muda só as chaves enviadas (null limpa) |
| DELETE | `/items/{itemKey}` | items.delete | Recusado (409) enquanto tiver filhos |
| GET | `/items/{itemKey}/history` | items.read | Revisões, da mais nova para a mais antiga |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | Listar, adicionar (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Editar (autor), excluir (autor ou admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | Listar, enviar (multipart `file`, até 25 MB) |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Baixar, remover |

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

Erros: `Projects.NotFound` (também para quem não é membro), `Projects.Forbidden` (papel insuficiente),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge`, `Items.TransitionNotAllowed`, `Items.InvalidReason`,
`Items.UnknownField`, `Items.FieldRequired`, `Items.InvalidFieldValue`, os erros `Process.*` e `Fields.*`
(`Process.CategoryRequired`, `Process.TypeInUse`, `Process.LevelInUse`, `Fields.NameTaken`…) e os erros de
validação de cada campo. Erros de validação respondem 422; conflitos, 409.

## Tools MCP

Em `Presentation/Mcp` (`ProjectTools`, `ItemTools`, `ProcessTools`, `FieldTools`); argumentos de texto são texto
simples, convertidos em blocos.

| Tool | O quê |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projetos; um com o processo (os ids que as tools de item e de processo usam) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Gerenciar projetos (template padrão agile) |
| `projects_list_items`, `projects_get_item` | Itens de um projeto (por tipo ou pai); um item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Criar (com `parentKey`, `reason`, `custom`); atualizar só os argumentos passados (`parentKey` vazio tira o pai); excluir |
| `projects_get_item_history` | As revisões |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | A discussão |
| `projects_list_attachments`, `projects_delete_attachment` | Arquivos; o envio passa pelo endpoint REST |
| `projects_create_level`, `projects_update_level`, `projects_reorder_levels`, `projects_delete_level` | Níveis do backlog |
| `projects_create_type`, `projects_update_type`, `projects_reorder_types`, `projects_delete_type` | Tipos de item; atualizar muda só os argumentos passados |
| `projects_add_state`, `projects_update_state`, `projects_reorder_states`, `projects_delete_state` | Os estados do fluxo de um tipo |
| `projects_set_transitions` | As transições de um tipo e os motivos |
| `projects_create_field`, `projects_update_field`, `projects_reorder_fields`, `projects_delete_field` | Campos customizados |
| `projects_set_type_fields` | Os campos customizados de um tipo, obrigatório e padrão |
