[← Quadros](README.md) · [English](../en/data-model.md)

# Modelo de dados

Schema `whiteboards`, migrations em `migrations/migrations/whiteboards/` (e a permissão do papel de membro em
`admin/20261216120003-insert-adm003-member-whiteboards`).

| Tabela | O quê | Colunas principais |
|---|---|---|
| `wbd001_board` | Um quadro ou modelo | `user_id`, `name` (≤ 100), `kind` (`board`/`template`), `item_count` (acompanha cada gravação), `archived_at`, `created_at`, `updated_at`; a última imagem: `picture_storage_backend`, `picture_storage_key`, `picture_version` (a versão do documento que ela mostra), `picture_taken_at`, `picture_x`/`_y`/`_w`/`_h` (a área do quadro que ela cobre, para recortar uma moldura) |
| `wbd002_board_content` | O documento do quadro | PK `board_id` (cascade), `document` jsonb, `version` (≥ 1, +1 por gravação), `updated_at` |
| `wbd003_image` | Uma imagem enviada, do usuário | `user_id`, `board_id` (onde foi enviada, opcional), `name`, `content_type`, `size_bytes`, `width`/`height` (em pé, depois do EXIF), `storage_backend`/`storage_key` (o original), `preview_storage_backend`/`preview_storage_key` (nulos quando o original é a própria prévia) |
| `wbd004_file_blob` | Bytes de imagens, prévias e imagens dos quadros | `file_name`, `content_type`, `size_bytes`, `content` bytea; o id da linha é a chave de armazenamento |
| `wbd005_board_version` | Estados anteriores do documento de um quadro (W8) | `board_id` (cascade), `number` (por quadro, único com ele), `created_at`, `source` (`edit`, `agent`, `restore`, `named`), `restored_from` (no estado guardado antes de uma restauração), `name` (≤ 80), `item_count`, `document` jsonb |

Os bytes das imagens ainda nunca são apagados, então uma versão anterior continua mostrando suas imagens.

**Histórico (W8).** Uma versão é uma cópia do documento do `wbd002` feita pelo banco no mesmo comando do salvamento
que o substitui: um salvamento recusado não guarda nada, e um salvamento que não muda nada também não. Quando:

- um salvamento da web, quando a versão mais nova tem 10 minutos ou mais (ou não há nenhuma);
- uma mudança pelas ferramentas do MCP, a menos que uma versão tenha sido guardada no último minuto;
- uma restauração, sempre (`restored_from` diz qual versão foi restaurada);
- "Salvar versão", com um nome.

Depois de guardar uma versão, as versões sem nome além das 100 mais novas são apagadas; as com nome ficam. Quadros
que existiam antes da W8 começam sem versões.

## O documento

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "shape", "shape": "flowchart.decision", "x": 0, "y": 0, "w": 160, "h": 110,
      "rotation": 0, "z": 3, "text": [ … ], "style": { "fill": "yellow", "align": "center" } },
    { "id": "…", "type": "connector", "from": { "item": "…", "anchor": "auto" }, "to": { "x": 400, "y": 80 },
      "routing": "elbow", "label": [ … ], "waypoints": [200, 160], "z": 4, "style": { "endArrow": "triangle" } }
  ],
  "board": { "background": "blue", "view": { "x": 0, "y": 0, "w": 1600, "h": 900 }, "lineJumps": true }
}
```

- `version` é a versão do formato (1); uma mudança de formato vem com uma migração na web.
- Todo item: `id` (string única), `type`, `x`, `y`, `w`, `h` (unidades do quadro, w/h > 0), `rotation` (0 ≤ r < 360),
  `z` (inteiro), `parent` opcional e os campos do tipo: `shape` e `sections` (forma), `icon` (ícone), `from`, `to`, `routing`, `label`,
  `waypoints` (conector), `title`, `order` (moldura), `direction`, `lanes` (raia), `image`, `name` (imagem), `points` (caneta),
  `text` e `style`. Conectores e grupos não têm caixa; grupos não têm `text` nem `style`, e os membros deles são os
  itens que os citam como `parent` (o MCP aceita `members` ao criar um).
- Rich text é uma lista de blocos do Notes (veja a [Visão geral](overview.md#itens)); uma string simples é lida como
  texto puro.
- No máximo 50.000 itens; a requisição com o documento inteiro tem limite de 16 MB.
- `locked` em qualquer item menos grupo. Conferências de `style`: `fillOpacity` 0,1 a 1, `fontSize` s / m / l / xl /
  auto, `font` sans / serif / mono / hand, `valign` top / middle / bottom; um item `text` pode ter `fill` `none`.
- `waypoints` (conector): coordenadas do quadro `[x1, y1, x2, y2, …]`, um número par de 2 a 100 números (W2 D2).
- Ícones (W4): `icon` é `lucide:<nome>` ou `simple:<slug>`, `w` igual a `h`, e `style` só `stroke` (ícone geral) ou
  `fill` (logo), `fontSize`, `font`, `align`. Incluir ou trocar um pela API recusa um nome que o conjunto não tem e
  lista até 5 parecidos; salvar o documento inteiro confere só o formato, então um nome que um conjunto futuro tirar é
  mantido. A lista de nomes e cores de marca do backend é `Domain/IconSets/icons.json`, gerada junto com os conjuntos
  do web por `client-web/scripts/build-board-icons.mjs`.
- Links e camadas (W5): `link` é uma URL (`https://`, `http://`, `mailto:`, até 2.048 caracteres) ou `item:<id>`,
  não em grupos nem conectores; `layer` cita uma camada de `board.layers`, ausente para a camada base, não em grupos.
  `board.layers` é `[{ id, name?, hidden?, locked? }]` com ids únicos, no máximo 50, e um nome (até 60 caracteres) em
  toda camada menos `base`. Pela API um link `item:` precisa citar um item do quadro (ou uma `key` da mesma chamada) e a
  camada precisa existir; salvar o documento inteiro só confere o formato. Trocar as camadas tira o `layer` dos itens
  cuja camada saiu.
- Itens estruturados (W6): um item `code` tem `code` (string, até 20.000 caracteres), `language` (plaintext, bash, c, cpp, csharp, css, dockerfile, go, html, java, javascript, json, kotlin, markdown, php, python, ruby, rust, sql, swift, typescript, yaml) e `style`
  só `lineNumbers` (booleano) e `codeTheme` (`board` ou `dark`). Uma `grid` tem `title` (até 200 caracteres), `cells`
  (1 a 50 linhas, todas do tamanho de `columns`; uma célula é `{ text?, fill? }`), `columns` (1 a 20 proporções
  positivas), `header` (booleano) e `style` `fill`, `fillOpacity`, `fontSize`, `font`, `align`. Um `card` tem `text`
  (frente), `back` (rich text), `flipped` (guardado só quando verdadeiro) e `style.backFill`. Pela API as células de uma
  grade podem ser strings, listas de blocos ou objetos, e as linhas curtas são completadas; as alturas são um primeiro
  palpite que o web ajusta ao abrir.
- Árvores (W3): `treeParent` (um item post-it, forma ou texto, também um desses três; sem ciclos), `treeLayout` só na
  raiz (`right`, `both`, `down`) e `collapsed` (booleano, guardado só quando verdadeiro). As linhas dos ramos não são
  itens. O `child` do catálogo de formas diz a forma que um nó novo daquela forma recebe (`mindmap.root` →
  `mindmap.topic` → `mindmap.subtopic`).
- `board` é opcional: `background` (uma cor da paleta ou `#rrggbb`), `view` (`x`, `y`, `w` > 0, `h` > 0) e
  `lineJumps` (booleano, W2 D4).
- A migração `20261216120013-update-wbd002-sticky-font-auto` pôs `fontSize` `auto` em todo post-it (W1 D3).
- Tipos e campos desconhecidos ficam como estão.
