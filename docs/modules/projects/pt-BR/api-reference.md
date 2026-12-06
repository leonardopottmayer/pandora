[← Projects](README.md) · [English](../en/api-reference.md)

# Referência da API

## REST

Base `api/v1/projects`. Campos de rich text vão como documento de blocos numa string JSON.

| Método | Rota | Permissão | O quê |
|---|---|---|---|
| GET | `/?archived=` | projects.read | Os projetos de que o usuário participa, com o papel |
| POST | `/` | projects.create | Criar (`key`, `name`, `description`, `template`); quem cria é admin |
| GET | `/{key}` | projects.read | O projeto, os níveis e os tipos com os estados |
| PUT | `/{key}` | projects.update | Renomear, mudar a descrição (admin) |
| POST | `/{key}/archive`, `/{key}/unarchive` | projects.update | (admin) |
| DELETE | `/{key}` | projects.delete | O projeto, os itens e os arquivos (admin) |
| GET | `/{key}/items?typeId=&parentId=` | items.read | Os itens, em resumo |
| POST | `/{key}/items` | items.create | Criar (`itemTypeId`, `parentId`, `stateId`, `title`, campos); member |
| GET | `/items/{itemKey}` | items.read | Um item (`PAN-12`), com a descrição também em texto |
| PUT | `/items/{itemKey}` | items.update | Todos os campos e a `version` com que foi carregado; 409 se desatualizado |
| DELETE | `/items/{itemKey}` | items.delete | Recusado (409) enquanto tiver filhos |
| GET | `/items/{itemKey}/history` | items.read | Revisões, da mais nova para a mais antiga |
| GET, POST | `/items/{itemKey}/comments` | items.read / items.update | Listar, adicionar (`body`) |
| PUT, DELETE | `/items/{itemKey}/comments/{id}` | items.update | Editar (autor), excluir (autor ou admin) |
| GET, POST | `/items/{itemKey}/attachments` | items.read / items.update | Listar, enviar (multipart `file`, até 25 MB) |
| GET, DELETE | `/items/{itemKey}/attachments/{id}` | items.read / items.update | Baixar, remover |

Erros: `Projects.NotFound` (também para quem não é membro), `Projects.Forbidden` (papel insuficiente),
`Projects.KeyTaken`, `Items.InvalidParent`, `Items.InvalidState`, `Items.Stale`, `Items.HasChildren`,
`Items.NotCommentAuthor`, `Items.FileTooLarge` e os erros de validação de cada campo.

## Tools MCP

Em `Presentation/Mcp` (`ProjectTools`, `ItemTools`); argumentos de texto são texto simples, convertidos em blocos.

| Tool | O quê |
|---|---|
| `projects_list_projects`, `projects_get_project` | Projetos; um com os tipos e estados (os ids que as tools de item usam) |
| `projects_create_project`, `projects_update_project`, `projects_set_project_archived`, `projects_delete_project` | Gerenciar projetos (template padrão agile) |
| `projects_list_items`, `projects_get_item` | Itens de um projeto (por tipo ou pai); um item |
| `projects_create_item`, `projects_update_item`, `projects_delete_item` | Criar (com `parentKey`); atualizar só os argumentos passados (`parentKey` vazio tira o pai); excluir |
| `projects_get_item_history` | As revisões |
| `projects_list_comments`, `projects_add_comment`, `projects_edit_comment`, `projects_delete_comment` | A discussão |
| `projects_list_attachments`, `projects_delete_attachment` | Arquivos; o envio passa pelo endpoint REST |
