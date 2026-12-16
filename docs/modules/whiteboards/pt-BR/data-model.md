[← Quadros](README.md) · [English](../en/data-model.md)

# Modelo de dados

Schema `whiteboards`, migrations em `migrations/migrations/whiteboards/`.

| Tabela | O quê |
|---|---|
| `wbd001_board` | Um quadro: `user_id`, `name`, `folder_id` (nulo na raiz), `item_count`, `archived_at`, `created_at`, `updated_at`. |
| `wbd002_board_content` | O documento (`document` jsonb) e a `version`, uma linha por quadro. |
| `wbd003_board_picture` | A última foto: o arquivo (`storage_backend`, `storage_key`), a `document_version` que mostra e a área do quadro que cobre (`x`, `y`, `w`, `h`), `taken_at`. |
| `wbd004_user_template` | Um template salvo pelo usuário: `name` e `document`. |
| `wbd005_image` | Uma imagem que os quadros mostram: `library_file_id`, o arquivo na biblioteca do usuário (nome, tamanho e a miniatura usada como prévia vêm de lá); `board_id` só registra de onde veio. As colunas antigas de arquivo não são mais gravadas. |
| `wbd006_file_blob` | O armazenamento de arquivos do módulo: os bytes das fotos dos quadros (e, até uma migration futura removê-los, das imagens copiadas para a biblioteca). |
| `wbd007_board_version` | Um estado anterior: `number`, `source` (`edit`, `agent`, `restore`, `named`), `restored_from`, `name`, `item_count`, `document`. |
| `wbd008_pack` | Um pacote: `key`, `owner_user_id` (nulo num pacote do sistema), `name`, `description`, `access` (`free`, `granted`), `revision`, `status` (`active`, `retired`). |
| `wbd009_pack_item` | Um item do pacote: `kind` (`shape`, `icon`, `template`), `key`, `name`, `tags`, `position`, `data` (jsonb), `category` (a categoria de um template na galeria: `flows`, `software`, `cloud`, `agile`, `workshops`, `research`, `strategy`, `presentations`). |
| `wbd010_pack_grant` | Quem pode usar um pacote liberado por concessão: `source` (`admin`, `purchase`), `granted_at`, `expires_at`. Nenhum pacote é concedido hoje. |
| `wbd011_folder` | Uma pasta de quadros: `user_id`, `parent_id` (nulo na raiz), `name`, `created_at`. |

## O documento

```json
{
  "version": 1,
  "board": { "background": "none" },
  "items": [
    { "id": "a1b2c3d4e5f6", "type": "sticky", "z": 1, "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0,
      "data": { "text": [{ "type": "paragraph", "content": [{ "text": "Ideas" }] }], "style": { "fill": "yellow" } } },
    { "id": "f6e5d4c3b2a1", "type": "connector", "z": 2,
      "data": { "from": { "item": "a1b2c3d4e5f6", "anchor": "auto" }, "to": { "x": 400, "y": 100 } } }
  ]
}
```

- Ids têm 12 letras e dígitos. `z` ordena; molduras e raias ficam embaixo dos outros itens.
- Campos comuns: `id`, `type`, `z`, `parent` (a moldura, raia ou grupo que o contém), `locked`, `tree`, `link` (um
  endereço `http`, `https` ou `mailto`, ou `item:<id>`, até 2.000 caracteres); `x`, `y`, `w`,
  `h`, `rotation` nos tipos com caixa. O resto vai em `data` (veja os [tipos de item](overview.md#tipos-de-item));
  campos desconhecidos são recusados.
- Os `id`s das colunas de uma `dbtable` são estáveis (1–40 letras, dígitos, `-`, `_`), para as referências
  sobreviverem a renomeações; os nomes das colunas são únicos na tabela, sem distinguir maiúsculas. `board.dialect` é
  `postgresql`, `mysql`, `sqlserver`, `oracle` ou `sqlite`.
- Os `id`s de participantes, passos e fragmentos de um `sequence` seguem a mesma regra. Ele tem 1–20 participantes,
  até 200 passos e 50 fragmentos; o `from` e o `to` de um passo são participantes dele, e o `from`, o `to` e os passos
  dos ramos de um fragmento são passos dele, em ordem.
- Um `chart` tem 1–50 categorias e 1–10 séries com `id`s únicos; cada série tem exatamente um valor (número ou
  `null`) por categoria.
- Um item `records` tem 1–20 campos com `id`s únicos, o primeiro de texto; campos de seleção e etiquetas têm 1–30
  opções (os outros nenhuma); até 500 registros, cada valor do tipo do campo (data como `yyyy-MM-dd`, seleção um id
  de opção, etiquetas ids de opção únicos, texto até 1.000 caracteres). Os ajustes das visões citam campos do tipo
  certo; o `max` da matriz é maior que 0 e `labels` tem quatro itens.
- `board.layers` tem até 20 `{ id, name, hidden?, locked? }` com ids únicos; o `layer` de um item nomeia uma delas.
- Um `slide` guarda itens como uma moldura e não tem pai; `notes` até 5.000 caracteres. Uma raia fica numa moldura ou
  num slide.
- Um `journey` tem 1–20 etapas e 1–12 raias com ids únicos; `cells` nomeia raias de texto e etapas (texto até 500),
  `scores` nomeia etapas (−2 a 2). Um `storymap` tem 1–30 atividades, até 100 passos (cada um nomeia uma atividade),
  1–10 versões e até 500 histórias (cada uma nomeia um passo e uma versão; texto até 300).
- O `data` de um template de pacote é um documento de quadro inteiro, validado como um salvo quando um quadro é criado
  a partir dele.
- Cores são nomes da paleta ou `#rrggbb`. Texto rico é uma lista de blocos (`paragraph`, `bulleted`, `numbered`, `todo`, `heading`, `quote`,
  `divider`; tipos de lista com subitens em `children`, título com `props.level` 1–3, tarefa com `props.checked`) com trechos `{ text, marks? }`, um subconjunto do formato de blocos do Notes validado por
  `RichText`.
