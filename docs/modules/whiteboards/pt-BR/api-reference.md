[← Quadros](README.md) · [English](../en/api-reference.md)

# Referência da API

## REST

Base `api/v1.0/whiteboards`. Tudo é do usuário: quadro ou imagem de outro usuário responde 404. Chaves de API
funcionam, então um agente envia uma imagem com `curl`.

| Método | Rota | Permissão | O quê |
|---|---|---|---|
| GET | `boards?archived=` | boards.read | Os quadros do usuário (sem os modelos), resumidos, com contagem de itens e datas |
| POST | `boards` | boards.create | Criar (`name`, `templateId` opcional: o nome de um pronto ou um modelo do usuário) |
| GET | `boards/{id}` | boards.read | O quadro com o documento (JSON cru) e a versão |
| PUT | `boards/{id}` | boards.update | Renomear (`name`) |
| POST | `boards/{id}/archive`, `boards/{id}/unarchive` | boards.update | |
| PUT | `boards/{id}/content` | boards.update | Salvar o documento inteiro: `{ document, version }`; 409 `Whiteboards.VersionConflict` quando a `version` está velha. Devolve a nova `{ version }`. Até 16 MB |
| POST | `boards/{id}/save-as-template` | templates.create | Um modelo a partir do quadro (`name` opcional) |
| PUT | `boards/{id}/picture` | boards.update | A imagem do quadro: multipart `file` (PNG, ≤ 2.048 px, ≤ 5 MB), `version`, `x`, `y`, `w`, `h` |
| GET | `boards/{id}/picture` | boards.read | O PNG da imagem |
| DELETE | `boards/{id}` | boards.delete | Um quadro ou um modelo do usuário |
| GET | `boards/{id}/versions?before=` | boards.read | O histórico do quadro (W8), do mais novo ao mais antigo, 100 por vez abaixo de `before`; sem documentos |
| GET | `boards/{id}/versions/{number}` | boards.read | Um estado anterior com o documento |
| POST | `boards/{id}/versions` | boards.update | "Salvar versão": o quadro como foi salvo por último, com um `name` (1 a 80 caracteres) |
| PATCH | `boards/{id}/versions/{number}` | boards.update | Dar nome a uma versão (`name`; vazio tira o nome) |
| POST | `boards/{id}/versions/{number}/restore` | boards.update | Torná-la o documento do quadro: `{ expectedVersion }`, 409 quando velha; o estado substituído é guardado antes. Devolve a nova `{ version }` |
| GET | `templates` | templates.read | Os modelos prontos (nomeados pelo idioma da interface) e os do usuário |
| POST | `images` | boards.update | Envio: multipart `file` (PNG, JPEG, GIF ou WebP, ≤ 20 MB) e `boardId` opcional; 422 `Whiteboards.UnsupportedImage` para bytes que não são imagem |
| GET | `images/{id}`, `images/{id}/preview` | boards.read | O original e a prévia, com cache imutável |

Erros (prefixo `Whiteboards.`): `NotFound`, `TemplateNotFound`, `ItemNotFound`, `ImageNotFound`, `NoPicture`,
`InvalidName`, `InvalidDocument`, `InvalidItem`, `InvalidPicture`, `VersionConflict`, `EmptyImage`, `ImageTooLarge`,
`UnsupportedImage`, `VersionNotFound`, `InvalidVersionName`.

## Tools MCP

Sob a feature flag `whiteboards`, com as mesmas permissões. O tópico `whiteboards` do guia explica itens, conectores,
contêineres, bibliotecas de formas e ícones com exemplos.

| Tool | O quê |
|---|---|
| `whiteboards_list_boards` | Os quadros, arquivados ou não |
| `whiteboards_get_board` | Os itens de um quadro como texto: id, tipo, forma, caixa, texto puro, estilo, pai, pontas dos conectores, link, camada, o código e a linguagem de um bloco de código, as células de uma grade e o verso e o lado de um cartão; e `board.layers`. Com `historyVersion`, um estado anterior |
| `whiteboards_list_versions` | O histórico do quadro: número, hora, origem, `restoredFrom`, nome, quantidade de itens (W8) |
| `whiteboards_restore_version` | Tornar um estado anterior o quadro de novo; o estado substituído é guardado, e dá para voltar |
| `whiteboards_get_board_picture` | A última imagem do quadro, ou uma moldura recortada dela, e se o quadro mudou desde então |
| `whiteboards_create_board` | Criar, opcionalmente de um modelo (`templateId`) |
| `whiteboards_rename_board`, `_archive_board`, `_unarchive_board`, `_delete_board` | |
| `whiteboards_list_templates`, `whiteboards_save_as_template` | |
| `whiteboards_list_shape_libraries` | O catálogo de formas: bibliotecas, formas, tamanhos padrão e seções |
| `whiteboards_add_items` | Incluir itens; uma `key` por item deixa uma chamada incluir formas e os conectores entre elas. Um `treeParent` (key ou id) inclui um nó de árvore: sem `x`/`y`, forma, tamanho, estilo e cor do ramo vêm do pai, e a árvore é arrumada. Um `icon` (`lucide:<nome>` ou `simple:<slug>`) inclui um ícone ou logo; um nome desconhecido falha com até 5 parecidos. `code`, `grid` e `card` recebem `code`, `language`, `lineNumbers`, `codeTheme`, `title`, `cells`, `columns`, `header`, `back`, `flipped`, `backFill` |
| `whiteboards_update_items` | Mudar só os campos citados, por item (inclusive `locked`, os `waypoints` de um conector e `treeParent` (vazio tira o nó da árvore), `treeLayout`, `collapsed`, o `icon` de um ícone, `link` e `layer` em qualquer item, texto vazio remove, e os campos de código, grade e cartão); as árvores são arrumadas depois |
| `whiteboards_update_board_settings` | Fundo, vista inicial (`clearView` remove a vista), saltos de linha e `layers` do quadro (a lista toda; vazia remove) |
| `whiteboards_align_items` | Alinhar ou distribuir itens |
| `whiteboards_delete_items` | Excluir itens, com os conectores e o conteúdo dos contêineres |
