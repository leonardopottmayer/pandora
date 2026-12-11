[← Quadros](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

- **Quadro** — um nome e um documento. A lista mostra os quadros do usuário, o último editado primeiro, com miniatura
  (a última foto); os arquivados ficam à parte.
- **Documento** — `{ "version": 1, "board": {…}, "items": [ … ] }`. `board` guarda as configurações do próprio quadro
  (`background`, `view`, `lineJumps`); o documento as aceita, mas o web reconstruído ainda não as desenha.
- **Item** — `{ id, type, z, parent?, locked?, tree?, data }`, mais `x`, `y`, `w`, `h`, `rotation` nos tipos com
  caixa. `z` ordena os itens; molduras ficam embaixo das raias, e raias embaixo de todo o resto. Os campos do tipo vão
  em `data`; um campo que o backend não conhece é recusado, com um erro dizendo qual.
- **Pacote** — um conjunto de formas, ícones e templates com uma chave (`basic`, `flowchart`, `lucide`…). Os quadros
  citam o conteúdo do pacote pela chave (`flowchart:decision`, `lucide:monitor`), então uma mudança no pacote aparece
  em todos os quadros. Doze pacotes do sistema vêm no código e são sincronizados na inicialização.
- **Template** — um documento de quadro salvo pelo usuário para começar quadros novos.
- **Histórico** — estados anteriores do documento, cada um com o motivo: `edit` (o web salvou depois de dez minutos
  sem versão guardada), `agent` (antes da alteração de um agente, no máximo uma por minuto), `restore` (antes de uma
  restauração) ou `named` (guardada à mão, com nome). As 100 versões sem nome mais novas ficam, as nomeadas sempre.
  A prévia abre uma versão só para leitura; restaurar guarda antes o estado atual.
- **Foto** — o último PNG que o web tirou do quadro, com a área do quadro que cobre e a versão do documento que mostra.
  É a miniatura da lista e o que os agentes olham (inteira, ou recortada numa moldura).

## Tipos de item

| Tipo | Caixa | Contém itens | `data` |
|---|---|---|---|
| `sticky` | sim | não | `text` (texto rico), `style` |
| `text` | sim | não | `text`, `style`; um texto solto deixado vazio some |
| `shape` | sim | não | `shape` (chave do pacote), `text`, `sections` (texto por divisão, como `attributes` e `methods` de uma classe UML), `style` |
| `connector` | não (posicionado pelas pontas) | não | `from`, `to` (um item e uma âncora, ou um ponto), `routing` (reto, cotovelo, curvo), `label`, `waypoints`, `style` |
| `frame` | sim | sim | `title`, `order` (ordem dos slides), `style` |
| `group` | não (a caixa dos membros) | sim | — |
| `swimlane` | sim | sim | `title`, `direction` (linhas ou colunas), `lanes` (`title`, `size`), `style` |
| `image` | sim | não | `image` (id de uma imagem enviada), `name` |
| `pen` | sim | não | `points`, `style` |
| `icon` | sim | não | `icon` (chave do pacote), `text`, `style` |
| `code` | sim | não | `code`, `language`, `style` (`lineNumbers`, `codeTheme`) |
| `grid` | sim | não | `title`, `cells` (`text`, `fill`), `columns`, `header`, `style` |
| `card` | sim | não | `text` (frente), `back`, `flipped`, `style` (`backFill`) |

**Árvores** (mapas mentais, organogramas): um post-it, forma ou texto pode ter `tree`: `parent` diz o nó pai, a raiz
guarda `layout` (`right`, `both` ou `down`) e `collapsed` esconde o galho de um nó. O web posiciona todos os nós a
partir da raiz e desenha as linhas dos galhos; excluir um nó leva o galho, no web e pelo MCP.

## Regras

- Um salvamento leva a versão que leu; salvar por cima de uma versão mais nova é recusado, e a página oferece
  recarregar.
- Itens travados não se movem, não mudam de tamanho nem de conteúdo, e não são excluídos junto com outros.
- Excluir uma moldura, raia ou grupo leva o que ela contém; excluir um item leva os conectores presos a ele.
- Imagens são do usuário: qualquer quadro dele pode mostrá-las. Até 20 MB; acima de 1024 px é gerada uma prévia WebP.

## Telas

- **Quadros** (`/whiteboards`): a lista com miniaturas, novo quadro (vazio ou de um template), renomear, arquivar,
  excluir.
- **Quadro** (`/whiteboards/:id`): o canvas com a barra de ferramentas à esquerda (seleção, post-it, texto, formas,
  conector, moldura, caneta, código, cartão, tabela, raias, ícones, imagem), a barra de estilo sobre a seleção e a
  barra de cima (desfazer, refazer, apresentar, buscar, histórico, zoom, exportar). Painéis: formas por pacote, ícones
  e logos, histórico com prévia. O modo apresentação percorre as molduras em ordem; exportar salva PNG, SVG ou PDF.
  `?` lista os atalhos.
