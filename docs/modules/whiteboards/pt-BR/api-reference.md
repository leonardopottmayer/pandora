[← Quadros](README.md) · [English](../en/api-reference.md)

# Referência da API

## REST

Sob `/api/v1.0/whiteboards`, atrás da feature flag `whiteboards`.

| Método | Rota | O quê | Permissão |
|---|---|---|---|
| GET | `/boards` | Os quadros do usuário (`archived` para os arquivados), cada um com seu `folderId`. | `boards.read` |
| POST | `/boards` | Cria um quadro, vazio ou de um template (`templateId` para um do usuário, `packTemplate` para um de pacote), em `folderId` ou na raiz. | `boards.create` |
| GET | `/boards/{id}` | Um quadro com o documento e a versão. | `boards.read` |
| PUT | `/boards/{id}` | Renomeia. | `boards.update` |
| PUT | `/boards/{id}/folder` | Move para uma pasta, ou para a raiz (`folderId` nulo). | `boards.update` |
| POST | `/boards/{id}/archive`, `/unarchive` | Arquiva, desarquiva. | `boards.update` |
| DELETE | `/boards/{id}` | Exclui o quadro, o histórico e a foto. | `boards.delete` |
| PUT | `/boards/{id}/content` | Salva o documento com a versão lida; uma versão mais nova responde conflito. | `boards.update` |
| GET | `/boards/{id}/versions` | O histórico, mais novo primeiro, de 100 em 100. | `boards.read` |
| GET | `/boards/{id}/versions/{number}` | Uma versão com o documento. | `boards.read` |
| POST | `/boards/{id}/versions` | Guarda o estado atual como versão nomeada. | `boards.update` |
| PATCH | `/boards/{id}/versions/{number}` | Renomeia uma versão. | `boards.update` |
| POST | `/boards/{id}/versions/{number}/restore` | Restaura uma versão (o estado atual é guardado antes). | `boards.update` |
| PUT | `/boards/{id}/picture` | Envia a foto do quadro (PNG de até 2048 px por lado e 5 MB) e a área que cobre. | `boards.update` |
| GET | `/boards/{id}/picture` | A última foto. | `boards.read` |
| POST | `/boards/{id}/save-as-template` | Salva o quadro como template. | `templates.create` |
| GET | `/templates` | Os templates do usuário. | `templates.read` |
| GET | `/templates/packs` | Os templates dos pacotes que o usuário pode usar (`template` é `pacote.chave`, `category` a da galeria). | `templates.read` |
| PUT | `/templates/{id}` | Renomeia um template. | `templates.update` |
| DELETE | `/templates/{id}` | Exclui um template. | `templates.delete` |
| POST | `/images` | Envia uma imagem (até 20 MB). | `boards.update` |
| GET | `/images/{id}`, `/images/{id}/preview` | Uma imagem, ou a prévia dela (a miniatura da biblioteca, até 400 px de lado). | `boards.read` |
| POST | `/images/from-library` | `{ libraryFileId, boardId? }`: uma imagem que já está na biblioteca, sem cópia. | `boards.update` |
| GET | `/folders` | As pastas do usuário, planas (`parentId` nulo na raiz). | `boards.read` |
| POST | `/folders` | Cria uma pasta (`name`, `parentId`). | `boards.create` |
| PUT | `/folders/{id}` | Renomeia. | `boards.update` |
| PUT | `/folders/{id}/parent` | Move para outra pasta ou para a raiz (`parentId`); não para dentro de si mesma nem das suas. | `boards.update` |
| DELETE | `/folders/{id}` | Exclui; os quadros e pastas dela vão para a pasta de cima. | `boards.update` |
| GET | `/packs` | Os pacotes que o usuário pode usar. | `packs.read` |
| GET | `/packs/{id}/items` | As formas, ícones e templates de um pacote. | `packs.read` |
| POST | `/import` | Código Mermaid ou arquivo draw.io (`format`: `mermaid` ou `drawio`, `source` até 500 KB) como itens de quadro posicionados a partir de (0, 0), com `warnings` do que ficou de fora; não altera quadro nenhum. | `boards.update` |

## Tools MCP

Agentes leem o tópico do guia `whiteboards` (`pandora_guide("whiteboards")`) antes de alterar um quadro.

| Tool | O quê |
|---|---|
| `whiteboards_list_boards`, `_get_board` | Os quadros; um quadro com o documento inteiro. |
| `whiteboards_create_board`, `_rename_board`, `_archive_board`, `_unarchive_board`, `_delete_board` | Ciclo de vida do quadro; `create_board` aceita `folderId`. |
| `whiteboards_list_folders`, `_create_folder`, `_rename_folder`, `_move_folder`, `_delete_folder`, `_move_board` | Pastas, e mover um quadro entre elas. |
| `whiteboards_add_items`, `_update_items`, `_delete_items` | Edição de itens no formato do documento; o estado anterior vira uma versão `agent` (no máximo uma por minuto). |
| `whiteboards_list_versions`, `_get_version`, `_save_version`, `_restore_version` | O histórico. |
| `whiteboards_get_board_picture` | A última foto, como imagem; com `frame`, recortada naquela moldura. |
| `whiteboards_add_library_image` | Disponibiliza a um quadro uma imagem que já está na biblioteca; a resposta é o id da imagem para usar num item `image`. |
| `whiteboards_list_templates`, `_save_as_template`, `_rename_template`, `_delete_template` | Templates. |
| `whiteboards_list_pack_templates` | Templates de pacote; `whiteboards_create_board` aceita um como `packTemplate`. |
| `whiteboards_list_packs`, `_list_pack_items` | Pacotes e suas formas e ícones, para citá-los pela chave. |
| `whiteboards_import_diagram` | Mermaid (fluxograma, sequência, classe, ER) ou draw.io desenhado num quadro em `x`, `y` (padrão: à direita do que já existe), organizado automaticamente; guarda uma versão `agent` como as tools de itens. |
