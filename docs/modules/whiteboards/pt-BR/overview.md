[← Quadros](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

| Conceito | O que é |
|---|---|
| **Quadro** | A tela infinita de um usuário: nome, documento, uma versão que cresce a cada gravação e uma imagem dele. Pode ser arquivado. |
| **Modelo** | Um quadro com `kind = template`: fica fora da lista de quadros e serve para começar quadros novos. Os prontos vêm com o módulo. |
| **Documento** | `{ "version": 1, "items": [...], "board": {...} }`, o quadro inteiro em JSON. O canvas só o desenha. |
| **Item** | Qualquer coisa no quadro: `sticky`, `text`, `shape`, `connector`, `frame`, `group`, `swimlane`, `image`, `pen`, `icon`, `code`, `grid`, `card`. Todo item tem `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z` e os campos do seu tipo. |
| **Biblioteca de formas** | Um conjunto nomeado de formas (`basic`, `flowchart`, `org`, `mindmap`, `bpmn`, `uml`, `er`, `dfd`, `vsm`, `ai`); uma forma é `biblioteca.nome`. |
| **Slide** | Uma moldura, no modo apresentação. |
| **Camada** | Um conjunto de itens com nome que se ocultam e travam juntos; todo quadro tem a camada base. |
| **Versão** | Um estado anterior do documento do quadro, guardado pelo histórico; pode ter um nome. |

## Regras

- **O desconhecido é mantido.** Um item de tipo ou forma que o motor não conhece, ou um campo que ele não conhece,
  fica como está e é desenhado como uma caixa tracejada, então um documento mais novo nunca perde dados num cliente
  mais velho.
- **Um documento, uma versão.** A web salva o documento inteiro com a versão que leu; versão velha é recusada (409
  `Whiteboards.VersionConflict`). O MCP edita item a item e tenta de novo uma vez num conflito.
- **Contêineres.** Um item diz em que moldura, grupo ou raia está com `parent`. Mover um contêiner move o conteúdo;
  excluir exclui o conteúdo e os conectores dele num passo só. Moldura não tem pai; o pai de uma raia só pode ser uma
  moldura; o de um conector só pode ser um grupo; um grupo sempre tem um membro; sem ciclos.
- **Conectores acompanham.** As pontas de um conector estão presas a itens ou soltas; ele não tem caixa própria.
  Excluir um item exclui os conectores dele no mesmo passo.
- **Imagens são do usuário**, não do quadro: qualquer quadro dele mostra o mesmo id de imagem.
- **Limites.** 50.000 itens por quadro, 20.000 caracteres de texto por item, 5.000 pontos por traço, 20 raias por
  pool, 20 MB por imagem.

## Itens

- **Texto:** `text` é um subconjunto do formato de blocos do Notes: `paragraph`, `bulleted`, `numbered` (listas
  aninham em `children`, 3 níveis) e as marcas negrito, itálico, sublinhado, tachado, código, link, cor e
  marca-texto. Uma string simples é lida como texto puro. `align` (left, center, right) é um campo de estilo. A web
  edita com um editor TipTap próprio (`components/text/`); o canvas desenha (`engine/textLayout.ts`).
- **Post-its e formas:** `fill`, `fillOpacity` (0,1 a 1), `stroke`, `fontSize` (s, m, l, xl, ou `auto`: o maior
  tamanho que cabe, nunca abaixo de 10 px; todo post-it começa em `auto`), `font` (sans, serif, mono, hand), `align` e
  `valign` (top, middle, bottom); as cores são a paleta do quadro (white, gray, black, yellow, orange, red, pink,
  purple, blue, cyan, green, lime), mapeadas para o tema, ou um hex `#rrggbb`. Post-its têm tamanhos prontos (P, M, G,
  quadrado ou largo 3:2). A fonte manuscrita é a Caveat (SIL Open Font License), embutida na web.
- **Texto livre** (`text`): texto sem caixa desenhada, `fill` `none` por padrão; tem a altura do texto e cresce ao
  digitar; se ficar vazio, é apagado. Ferramenta T.
- **Trava:** `locked: true` em qualquer item menos grupo. Um item travado pode ser selecionado e destravado
  (Ctrl+Shift+L), mas não movido, redimensionado, editado, estilizado, apagado nem agrupado, e a seleção por área o
  ignora. Só a web aplica a trava; o MCP lê e define.
- **Copiar e colar estilo** (Ctrl+Alt+C, Ctrl+Alt+V): o estilo do primeiro item selecionado, colado nas chaves que
  cada item aceita, um passo de desfazer.
- **Formas básicas:** retângulo, arredondado, elipse, losango, triângulo, estrela, as setas (direita, esquerda,
  dupla), pentágono, hexágono, octógono, paralelogramo, trapézio, cilindro, nuvem, cruz, balão de fala, as chaves
  (esquerda, direita) e chevron. A barra mostra as cinco primeiras; todas estão em "Mais formas".
- **Bibliotecas de formas:** o catálogo (nomes, tamanhos e cores padrão, seções) é `Domain/Shapes/shapes.json`, que
  os testes do motor também leem. Algumas formas têm **seções**, rich text por chave ao lado do `text` principal
  (`uml.class`: `attributes`, `methods`; `er.entity`: `attributes`; `org.person`: `role`…), desenhadas em
  compartimentos que dividem a altura pelas linhas; um duplo clique edita a que está sob o ponteiro. "Mais formas"
  abre as bibliotecas com busca; a última usada fica na barra.
- **Conectores:** um botão inverte as pontas. As pontas são `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) ou um ponto solto
  `{ x, y }`, nunca outro conector. `routing` é `straight`, `curved` ou `elbow`; `label` é rich text. Estilo:
  `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` e `endArrow` (none, arrow, triangle,
  circle, diamond, as vazadas `triangle-open`, `circle-open`, `diamond-open` da UML e o pé de galinha `er-one`,
  `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` do ER). Com a ferramenta de seleção, passar o mouse num item
  (ou selecioná-lo) mostra as âncoras; arrastar de uma desenha um conector, e um clique numa (adição rápida) põe uma
  cópia do item (mesmo tipo, forma, tamanho e estilo, sem texto) daquele lado, a 80 unidades e depois do que estiver
  no caminho, conectada e em edição de texto; passar o mouse na âncora mostra a cópia apagada antes. Não vale para
  itens travados, contêineres e imagens.
- **Dobras:** `waypoints` (pontos do quadro `[x1, y1, …]`, no máximo 50) são as dobras por onde o conector passa. Um
  conector selecionado mostra uma alça pequena no meio de cada trecho (no cotovelo, de cada trecho interno, que anda
  de lado) e uma em cada dobra: arrastar um meio cria uma dobra, arrastar uma dobra a move (com encaixe, como os
  itens), um clique duplo a tira, e "Tirar as dobras" no painel de estilo tira todas. Trocar o caminho as descarta.
  Elas ficam no lugar quando um item da ponta se move e andam junto quando as duas pontas se movem.
- **Saltos de linha:** com `board.lineJumps` ligado (menu do quadro), um conector reto ou de cotovelo desenha um
  arquinho onde cruza um conector abaixo dele (`z` menor); curvas cruzam sem salto. As exportações também desenham.
- **Mapas mentais e árvores:** post-its, formas e texto livre podem ser nós de uma árvore. Um nó cita o pai em
  `treeParent`; a raiz guarda o `treeLayout` da árvore: `right` (mapa mental para a direita), `both` (mapa mental dos
  dois lados, cada filho da raiz do lado em que está) ou `down` (organograma). As linhas entre os nós são desenhadas
  pelo motor a partir da árvore, nunca gravadas. Depois de qualquer mudança toda árvore é arrumada de novo no mesmo
  passo de desfazer: níveis a 80 de distância na horizontal (60 para baixo), irmãos a 20, na ordem do eixo transversal
  (arrastar um nó para cima ou para baixo o reordena). Com um item selecionado, **Tab** inclui um filho (um item
  solto vira raiz: `down` para formas `org.*`, `right` para as outras); editando o texto de um nó, **Tab** encerra e
  inclui um filho, **Enter** um irmão, **Shift+Enter** é nova linha, e dentro de uma lista as teclas fazem o de
  sempre; o que se digita enquanto o próximo nó abre entra nele. Um nó novo copia forma, tamanho e estilo do pai (a
  raiz de um mapa mental dá `mindmap.topic`, um tópico dá `mindmap.subtopic`), e em `right` e `both` cada filho da
  raiz ganha a próxima cor de ramo (blue, green, orange, purple, red, cyan, pink, lime, yellow) como `stroke`, que os
  nós abaixo mantêm. O círculo no lado de fora de um nó recolhe a subárvore (`collapsed: true`) e passa a mostrar
  quantos nós ela esconde. Soltar um nó sobre outro o torna filho dele; arrastá-lo para longe da árvore o tira dela.
  Apagar um nó apaga a subárvore; copiar um nó copia a subárvore, e um nó copiado cujo pai fica para trás vira raiz.
  O painel de estilo troca o layout de uma raiz selecionada; trocar para `both` manda um filho sim, um não da raiz
  para a esquerda.
- **Molduras:** uma caixa com `title` (≤ 200 caracteres) e `style.fill` (uma cor ou `none`), sem rotação, desenhada
  abaixo de todos os outros itens. Um item entra na moldura onde seu centro é solto e sai quando é arrastado para
  fora. O `order` da moldura define o lugar dela como slide; as sem `order` seguem pela posição. A ferramenta de
  moldura oferece tamanhos prontos (A4, Carta, 16:9, 4:3, 1:1, celular, tablet, desktop), postos com um clique, e o
  painel de estilo redimensiona uma moldura para um deles.
- **Configurações do quadro:** `board.background` (uma cor da paleta ou `#rrggbb`; sem ela, segue o tema),
  `board.view` (`{ x, y, w, h }`, a área em que o quadro abre; sem ela, enquadra o conteúdo) e `board.lineJumps`,
  pelo menu do quadro.
  Ficam gravadas com o quadro, mas o Ctrl+Z não as desfaz.
- **Grupos:** só `id`, `type`, `z` e um `parent` opcional; a caixa é a dos membros. Ctrl+G e Ctrl+Shift+G.
- **Raias:** um pool com `title`, `direction` (`horizontal`: raias são linhas, `vertical`: colunas) e `lanes`
  (`{ title, size }`, tamanhos relativos, então redimensionar o pool escala as raias). Guarda os itens soltos nas
  raias; os itens de uma raia são achados pela posição. Arrastar a linha entre duas raias as redimensiona; um duplo
  clique renomeia o pool ou uma raia.
- **Ícones:** `icon` cita um ícone geral (`lucide:<nome>`, do Lucide) ou um logo de tecnologia
  (`simple:<slug>`, de uma seleção do Simple Icons). Um ícone é quadrado (64 por padrão), mantém a proporção, recebe
  conectores e tem um rótulo embaixo (`text`, uma linha por parágrafo). Um ícone geral é desenhado com `style.stroke`
  (padrão `black`); um logo é preenchido com `style.fill`, a cor da marca ao ser colocado, que o painel de estilo troca
  e devolve ("Cor da marca"). Um logo perto demais da cor do quadro é desenhado em tinta para continuar visível. Os
  dois conjuntos carregam no primeiro uso, um pedaço cada; "Mais formas" busca formas, ícones e logos numa caixa só, e
  um clique coloca o ícone escolhido. Os nomes e as licenças estão em `client-web/src/modules/whiteboards/icons/LICENSES.md`.
- **Imagens:** `image` (o id) e `name`. PNG, JPEG, GIF ou WebP, medidas em pé (EXIF); uma prévia WebP de até 1024 px é
  feita para as maiores, e o canvas só carrega o original quando o desenha maior que isso. Entram pelo botão da barra,
  colando ou soltando; o redimensionamento pelo canto mantém a proporção, a não ser com Shift.
- **Caneta:** `points` é uma lista plana `x0, y0, x1, y1, …` relativa à caixa do item (0 a 1), então redimensionar
  escala o traço; `stroke` e `strokeWidth`. A caneta suaviza enquanto desenha e simplifica no fim do traço; a borracha
  remove os traços inteiros que toca.
- **Busca e lista:** Ctrl+F abre uma barra de busca no texto, nos títulos e nos rótulos do que está visível
  (sem diferenciar maiúsculas e acentos), na ordem de leitura; Enter e Shift+Enter passam pelos resultados, cada um
  centralizado e contornado, e um resultado dentro de um nó recolhido abre o ramo. O painel "Lista" mostra o quadro na
  ordem de leitura (molduras na ordem da apresentação, depois o resto de cima para baixo, o conector sob a sua origem);
  um clique centraliza o item.
- **Links:** qualquer item menos grupo e conector pode ter `link`: uma URL (`https`, `http`, `mailto`) ou
  `item:<id>`. Uma marquinha no canto superior direito segue o link (Ctrl+clique no item também): a URL abre numa aba
  nova, o link de item centraliza e seleciona o destino e mostra "Voltar" (Alt+←). O link para um item apagado aparece
  riscado. "Copiar link" dá o endereço do quadro com `?item=<id>`, que abre o quadro nesse item.
- **Camadas:** `board.layers` nomeia conjuntos de itens que se ocultam e travam juntos; a camada base sempre
  existe. Elas não mudam o que fica por cima (isso continua no `z`). Uma camada oculta não é desenhada, clicada,
  selecionada, buscada nem exportada; uma travada não se move nem se edita. Itens novos vão para a camada ativa; apagar
  uma camada leva os itens para a base.
- **Blocos de código:** `code` (texto puro, até 20.000 caracteres), `language` (uma de 22, `plaintext` quando
  ausente), `style.lineNumbers` e `style.codeTheme` (`board`, que segue o claro ou escuro do quadro, ou `dark`). As
  cores vêm do highlight.js, carregado no primeiro bloco de código; a altura segue as linhas. O clique duplo abre um
  editor simples sobre o bloco (Tab e Shift+Tab indentam, Esc ou um clique fora termina).
- **Grades:** `title`, `cells` (linhas de `{ text, fill }`, rich text, até 50 linhas por 20 colunas), `columns`
  (proporções, então redimensionar as mantém) e `header` (a primeira linha tingida). As linhas crescem
  com o texto. Tab e Shift+Tab passam de célula enquanto digita, Enter vai para a célula de baixo. Clicar numa grade
  selecionada escolhe uma célula: o painel de estilo então inclui ou tira a linha ou coluna dela e define o
  preenchimento. Arrastar a linha de uma coluna muda a largura.
- **Cartões que viram:** frente `text`, `back`, `flipped` e `style.backFill`. O botão redondo no canto vira o
  cartão (um passo de desfazer); o clique duplo edita o lado à mostra. A busca acha qualquer lado e vira o cartão
  cujo resultado está só no verso.
- **Arquivo do quadro:** "Exportar arquivo do quadro" salva um `.board.json` com o documento e as imagens em
  base64 (aviso acima de 50 MB); "Importar quadro" na lista cria um quadro novo a partir dele, enviando as imagens de novo.
- **Histórico:** o quadro guarda estados anteriores de si mesmo: um a cada 10 minutos de edição, um antes de
  cada mudança de um agente (no máximo um por minuto), um antes de cada restauração, e os salvos à mão com um nome. O
  botão de relógio no cabeçalho abre a lista, do mais novo ao mais antigo (a mesma origem dentro de uma hora aparece
  como uma linha até ser aberta). Uma linha mostra aquele estado no canvas, só para leitura (mover, zoom, busca, a
  lista, selecionar tudo e copiar), com "Restaurar" e "Voltar ao atual"; o quadro vivo embaixo mantém o que não foi
  salvo. Restaurar espera o quadro estar salvo, guarda o quadro como estava e abre o restaurado com o desfazer vazio.
  Ficam as 100 versões sem nome mais novas; as com nome, sempre.

## Telas

- **Lista de quadros** (`/whiteboards`): miniaturas (a imagem do quadro), novo quadro, renomear, arquivar, excluir;
  arquivados à parte.
- **Novo quadro:** uma galeria com em branco, os modelos prontos (Brainstorm, Retrospectiva, Kanban, Plano da semana,
  Fluxograma, Organograma, Mapa mental, Processo BPMN, Diagrama de classes UML, Diagrama ER, Fluxograma
  multifuncional, Diagrama de Venn, Espinha de peixe, Prós e contras, Árvore de decisão, Mapa conceitual, Diagrama de
  fluxo de dados, Arquitetura de nuvem; nomeados pelo idioma da interface) e os do usuário, que são abertos, renomeados e excluídos dali.
- **Quadro** (`/whiteboards/:id`): a barra de ferramentas à esquerda, o painel de estilo sobre a seleção, o minimapa
  embaixo à direita (mostrado ou escondido, guardado no navegador), o cabeçalho com apresentar, buscar, os painéis
  Lista, Histórico, Camadas e Molduras à direita, desfazer e refazer, e o menu do quadro (exportar, arquivo do quadro,
  "Salvar como modelo", as configurações do quadro). Ao redimensionar, a medida aparece embaixo do item.
- **Área de transferência:** copiar, recortar e colar passam pela área de transferência do sistema, os itens como JSON
  em `application/x-pandora-whiteboard` mais o texto puro, então colam entre quadros e abas; texto puro de fora vira um
  post-it. Ctrl+D e Alt+arrastar duplicam.
- **Exportar** (Ctrl+Shift+E): o quadro inteiro, a moldura selecionada ou a seleção, com margem de 40 unidades, sempre
  no tema claro. PNG em 1x, 2x ou 4x (até 8.192 px por lado), transparente ou não; SVG (imagens embutidas); PDF (uma
  página por moldura na ordem de apresentação, ou uma página).
- **Modo apresentação** (Ctrl+Enter): tela cheia, uma moldura por vez ajustada à tela; →, ↓, Espaço, Page Down, Enter
  ou um clique avançam, ←, ↑, Page Up, Backspace voltam, Home e End, Esc sai; só leitura, links abrem. O painel de
  molduras reordena os slides arrastando.
- **Imagem do quadro:** a web guarda um PNG do quadro (até 2.048 px, tema claro), tirado quando ocioso depois de
  gravar (no máximo uma vez por minuto), ao abrir um quadro com a imagem velha e ao sair com uma pendente. É a
  miniatura da lista e o que um agente vê.

## Atalhos

`?` mostra os atalhos no quadro.

| Teclas | O quê |
|---|---|
| V, N, T, R, O, D, C, F, P, E | Seleção, post-it, texto, retângulo, elipse, losango, conector, moldura, caneta, borracha |
| Ctrl+C, Ctrl+X, Ctrl+V, Ctrl+D | Copiar, recortar, colar, duplicar |
| Ctrl+G, Ctrl+Shift+G | Agrupar, desagrupar |
| Ctrl+], Ctrl+[, Ctrl+Shift+], Ctrl+Shift+[ | Avançar, recuar, para a frente, para trás |
| Ctrl+Z, Ctrl+Shift+Z | Desfazer, refazer |
| Ctrl+A, Delete, Enter | Selecionar tudo, excluir, editar texto |
| Setas | Mover de leve |
| Espaço (segurando) | Arrastar a vista |
| +, −, 0, 1 | Aproximar, afastar, 100 %, ajustar |
| Alt (segurando) | Sem encaixe |
| Ctrl+Shift+L | Travar ou destravar |
| Ctrl+Alt+C, Ctrl+Alt+V | Copiar estilo, colar estilo |
| Clique numa âncora | Adição rápida: uma cópia conectada daquele lado |
| Clique duplo numa dobra | Tirar a dobra |
| Ctrl+Shift+E, Ctrl+Enter | Exportar, apresentar |
| Tab | Incluir um filho no item selecionado (nó de árvore, ou árvore nova) |
| Tab, Enter (editando um nó) | Próximo nó: um filho, um irmão |
| Clique no círculo de um nó | Recolher ou expandir a subárvore |
| Ctrl+F, Enter, Shift+Enter | Buscar, próximo resultado, resultado anterior |
| Ctrl+clique, Alt+← | Seguir o link de um item, voltar para onde o link foi seguido |
