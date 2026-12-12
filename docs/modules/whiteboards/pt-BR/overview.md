[← Quadros](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

- **Quadro** — um nome e um documento. A lista mostra os quadros do usuário, o último editado primeiro, com miniatura
  (a última foto); os arquivados ficam à parte.
- **Pasta** — quadros podem ficar em pastas, aninhadas quanto se quiser; um quadro fica numa pasta ou na raiz.
  Excluir uma pasta move os quadros e pastas dela para a pasta de cima; nada mais é excluído.
- **Documento** — `{ "version": 1, "board": {…}, "items": [ … ] }`. `board` guarda as configurações do próprio quadro
  (`background`, `view`, `lineJumps`, `dialect`): a cor de fundo (`none` é liso, sem pontos), a vista em que o quadro
  abre, os saltos de linha onde conectores se cruzam e o banco para o qual sugere os tipos das colunas de um modelo.
- **Item** — `{ id, type, z, parent?, locked?, tree?, link?, data }`, mais `x`, `y`, `w`, `h`, `rotation` nos tipos com
  caixa. `z` ordena os itens; molduras ficam embaixo das raias, e raias embaixo de todo o resto. Os campos do tipo vão
  em `data`; um campo que o backend não conhece é recusado, com um erro dizendo qual.
- **Pacote** — um conjunto de formas, ícones e templates com uma chave (`basic`, `flowchart`, `lucide`…). Os quadros
  citam o conteúdo do pacote pela chave (`flowchart:decision`, `lucide:monitor`), então uma mudança no pacote aparece
  em todos os quadros. Vinte e dois pacotes do sistema vêm no código e são sincronizados na inicialização, entre eles
  ícones de nuvem (AWS, Azure, Google Cloud, Kubernetes) e controles de wireframe.
- **Template** — um documento de quadro para começar quadros novos: salvo pelo usuário, ou vindo de um pacote (93 vêm
  nos pacotes do sistema: um por tipo de diagrama, como fluxograma, BPMN, mapa mental, organograma, UML e modelo de
  banco, mais quadros de oficina em cinco pacotes só de templates: reuniões e retrospectivas, ideação, pesquisa e design,
  ágil, estratégia; e telas e arquiteturas de nuvem nos pacotes de wireframe e de nuvem). Cada template de pacote
  diz sua categoria na galeria: flows, software, cloud, agile, workshops, research, strategy ou presentations.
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
| `pen` | sim | não | `points`, `highlight`, `style` |
| `icon` | sim | não | `icon` (chave do pacote), `text`, `style` |
| `code` | sim | não | `code`, `language`, `style` (`lineNumbers`, `codeTheme`) |
| `grid` | sim | não | `title`, `cells` (`text`, `fill`), `columns`, `header`, `style` |
| `card` | sim | não | `text` (frente), `back`, `flipped`, `style` (`backFill`) |
| `dbtable` | sim, nunca girada | não | `name`, `schema`, `comment`, `columns` (`id`, `name`, `type`, `pk`, `nn`, `uk`, `identity`, `default`, `check`, `comment`), `uniques`, `indexes`, `checks`, `style` |
| `sequence` | sim, nunca girado | não | `participants` (`id`, `name`, `kind`: participant ou actor), `steps` (`id`, `kind`: sync, async, reply ou note; `from`, `to`, `text`), `fragments` (`id`, `kind`: alt, opt, loop ou par; `label`, `from`, `to`, `branches` com `step` e `label`), `style` |
| `chart` | sim, nunca girado | não | `kind` (`column`, `bar`, `line`, `area`, `pie`, `donut`), `stacked`, `title`, `categories`, `series` (`id`, `name`, `values`, `color`), `legend`, `labels`, `style` |
| `records` | sim, nunca girado | não | `title`, `view` (`table`, `kanban`, `timeline`, `matrix`), `fields` (`id`, `name`, `type`: `text`, `number`, `select`, `tags`, `date`, `checkbox`; `options` em select e tags), `records` (`id`, `values` por id de campo), `kanban` (`group`), `timeline` (`start`, `end`, `group`, `scale`), `matrix` (`x`, `y`, `max`, `labels`), `style` |
| `doc` | sim, nunca girado | não | `text` (texto rico com títulos, tarefas, citações e divisórias), `style` |
| `slide` | sim, nunca girado, 16:9 | sim | `title`, `notes` (notas do apresentador), `order`, `style` |
| `journey` | sim, nunca girado | não | `title`, `stages` (`id`, `name`), `lanes` (`id`, `name`, `kind`: text ou emotion, `color`), `cells` (raia → etapa → texto), `scores` (etapa → −2 a 2), `style` |
| `storymap` | sim, nunca girado | não | `title`, `activities` (`id`, `name`, `color`), `steps` (`id`, `name`, `activity`), `releases` (`id`, `name`), `stories` (`id`, `step`, `release`, `text`), `style` |

**Diagramas de sequência**: um item `sequence` guarda o diagrama inteiro. Os participantes se espalham pela largura
e a altura acompanha os passos. Uma mensagem síncrona abre uma barra de ativação no destino e a próxima resposta dele
a fecha; uma mensagem para si mesmo desenha um laço. O `to` de uma nota é opcional (ela vai de `from` a `to`). Um
fragmento vai de um passo a outro, e cada ramo começa num passo dentro dele (o `else` de um `alt`). Nomes e textos se
editam no quadro (Enter acrescenta a próxima mensagem); tipos, ordem e fragmentos no painel lateral.

**Gráficos**: um item `chart` desenha os próprios números: um valor (ou `null`, um buraco) por categoria em cada
série. Colunas e barras ficam agrupadas ou empilhadas (`stacked`), linhas se interrompem nos buracos, áreas preenchem
até o zero; pizza e rosca desenham a primeira série, uma fatia por categoria. A barra de estilo troca o tipo sem perder
os dados; o painel lateral edita os números numa grade e a preenche com linhas coladas de uma planilha. Séries sem
`color` pegam a paleta em ordem.

**Registros**: um item `records` é uma tabelinha de campos tipados mostrada de quatro jeitos, trocados na barra de
estilo sem perder nada. A tabela lista todos os registros; o kanban põe um cartão por registro na coluna da sua opção
de seleção (mais uma para sem valor); a linha do tempo desenha uma barra da data de início à de fim, um losango quando
não há fim, agrupada por uma seleção, em escala de dias, semanas ou meses com uma linha no dia de hoje; a matriz 2×2
põe cada registro por dois campos numéricos em eixos de 0 a `max`, com um rótulo por quadrante. Com o item
selecionado, arrastar no quadro move um cartão para outra coluna, move uma barra ou estica o fim em dias inteiros, ou
posiciona um ponto. O painel lateral edita os ajustes da visão, campos, opções e registros, e troca os registros por
linhas coladas de uma planilha (a primeira linha nomeia os campos; colunas novas viram campos de tipo adivinhado).

**Formatos (W5)**: um `doc` é uma página de texto rico com títulos, tarefas (clicar na caixinha marca), citações e
divisórias. Um `slide` é uma moldura 16:9 com notas do apresentador; um quadro com slides apresenta os slides no lugar
das molduras, N mostra as notas durante a apresentação e o painel lateral ordena os slides e edita as notas. Um mapa
de jornada (`journey`) tem etapas na horizontal e raias na vertical: raias de texto guardam uma nota por etapa
(escrita no quadro), uma raia de emoção desenha notas de −2 a 2 como uma curva cujos pontos se arrastam com o mapa
selecionado. Um mapa de histórias (`storymap`) tem atividades, seus passos e faixas de versão; o + numa célula cria
uma história e os cartões se arrastam entre células. Etapas, raias, atividades, passos e versões dos dois mapas ficam
no painel lateral. **Camadas** (`board.layers`, `layer` no item) escondem ou travam conjuntos inteiros de itens; o
empilhamento continua pelo `z`. **Adesivos** são emojis Twemoji como ícones `emoji.<código>`, na aba Adesivos do
painel de ícones.

**Modelos de banco**: um conector entre duas `dbtable`s pode ter `reference`: `columns` (pares de uma coluna da filha
e a coluna do pai a que ela se refere), `name`, `onDelete`, `onUpdate`. Uma coluna só é chave estrangeira por meio de
uma referência. O web desenha a linha da linha da coluna FK até a linha da coluna referenciada, com pés de galinha e
traço calculados pelas colunas (pai um ou zero-um pelo NOT NULL, filhos zero-um ou muitos pela unicidade, contínua
quando identificadora). Desenhar um conector de uma tabela a outra cria a referência, acrescentando as colunas FK à
filha quando o arrasto não começou numa delas. Remover uma coluna tira os pares que a usavam, e uma referência que
fica sem nenhum.

**Árvores** (mapas mentais, organogramas): um post-it, forma ou texto pode ter `tree`: `parent` diz o nó pai, a raiz
guarda `layout` (`right`, `both` ou `down`) e `collapsed` esconde o galho de um nó. O web posiciona todos os nós a
partir da raiz e desenha as linhas dos galhos; excluir um nó leva o galho, no web e pelo MCP.

## Regras

- Um salvamento leva a versão que leu; salvar por cima de uma versão mais nova é recusado, e a página oferece
  recarregar.
- Itens travados não se movem, não mudam de tamanho nem de conteúdo, e não são excluídos junto com outros.
- Excluir uma moldura, raia ou grupo leva o que ela contém; excluir um item leva os conectores presos a ele; remover
  uma coluna de tabela tira os pares de referência que a usavam.
- Imagens são do usuário: qualquer quadro dele pode mostrá-las. Até 20 MB; acima de 1024 px é gerada uma prévia WebP.

## Telas

- **Quadros** (`/whiteboards`): o caminho da pasta aberta no topo, depois as pastas e quadros dela numa lista só,
  pastas primeiro; a pasta aberta fica em `?folder=`. Clicar numa pasta abre; clicar num trecho do caminho volta. A
  busca procura em todas as pastas e mostra o caminho de cada resultado. Nova pasta (dentro da aberta); o menu de uma
  pasta ou quadro tem renomear, Mover para… e excluir; um quadro ou pasta arrastado para a linha de uma pasta ou um
  trecho do caminho vai para lá. Novo quadro entra na pasta aberta: vazio, de um template de pacote ou de
  um do usuário; a galeria tem busca e uma coluna com Seus modelos e as categorias, e só desenha a miniatura quando o
  cartão aparece. Renomear, arquivar, excluir.
- **Quadro** (`/whiteboards/:id`): o canvas com a barra de ferramentas à esquerda (seleção, post-it, texto, forma,
  mais formas, caneta, conector, moldura, e cinco grupos que abrem uma lista e mostram a última ferramenta usada:
  diagramas — tabela de banco, sequência, raias, código; dados — registros, gráfico, tabela, cartão; mapas — jornada,
  mapa de histórias; documentos — doc, slide; mídia — ícones e adesivos, imagem), a barra de estilo sobre a seleção e a
  barra de cima (desfazer, refazer, apresentar, buscar, histórico, zoom, exportar). Painéis: formas por pacote, ícones
  e logos, histórico com prévia, e os detalhes de uma tabela de banco ou referência (colunas, chaves, checks, índices,
  o banco do quadro; pares e ações). O modo apresentação percorre as molduras em ordem; exportar salva PNG, SVG ou PDF.
  `?` lista os atalhos. O menu de mais ações guarda as configurações do quadro (fundo, saltos de linha, a vista em que
  abre) e **Importar diagrama**: código Mermaid (fluxograma, sequência, classe, ER) ou arquivo .drawio, organizado e
  colocado no meio da vista, desfeito de uma vez.
- **Ajudas de desenho:** um post-it, forma ou texto selecionado mostra um ponto fora de cada lado; um clique põe ali
  uma cópia conectada (adição rápida), arrastar desenha um conector. Mover encaixa nas bordas e centros dos itens à
  vista, com guias vermelhas (Alt move livre). Ctrl+Alt+C e Ctrl+Alt+V copiam e colam um estilo. O link de um item (um
  endereço, ou uma moldura do quadro) aparece como uma marca no canto que o abre. A caneta tem quatro modos: caneta,
  marca-texto, borracha (traços inteiros) e laço (seleciona o que circula por inteiro).
