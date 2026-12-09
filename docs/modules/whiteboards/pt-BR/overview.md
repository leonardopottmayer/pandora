[← Quadros](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

| Conceito | O que é |
|---|---|
| **Quadro** | A tela infinita de um usuário: nome, documento, uma versão que cresce a cada gravação e uma imagem dele. Pode ser arquivado. |
| **Modelo** | Um quadro com `kind = template`: fica fora da lista de quadros e serve para começar quadros novos. Os prontos vêm com o módulo. |
| **Documento** | `{ "version": 1, "items": [...] }`, o quadro inteiro em JSON. O canvas só o desenha. |
| **Item** | Qualquer coisa no quadro: `sticky`, `shape`, `connector`, `frame`, `group`, `swimlane`, `image`, `pen`. Todo item tem `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z` e os campos do seu tipo. |
| **Biblioteca de formas** | Um conjunto nomeado de formas (`basic`, `flowchart`, `org`, `mindmap`, `bpmn`, `uml`, `er`); uma forma é `biblioteca.nome`. |
| **Slide** | Uma moldura, no modo apresentação. |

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
- **Post-its e formas:** `fill`, `stroke`, `fontSize` e `align`; as cores são a paleta do quadro (white, gray, black,
  yellow, orange, red, pink, purple, blue, cyan, green, lime), mapeadas para o tema, ou um hex `#rrggbb`.
- **Bibliotecas de formas:** o catálogo (nomes, tamanhos e cores padrão, seções) é `Domain/Shapes/shapes.json`, que
  os testes do motor também leem. Algumas formas têm **seções**, rich text por chave ao lado do `text` principal
  (`uml.class`: `attributes`, `methods`; `er.entity`: `attributes`; `org.person`: `role`…), desenhadas em
  compartimentos que dividem a altura pelas linhas; um duplo clique edita a que está sob o ponteiro. "Mais formas"
  abre as bibliotecas com busca; a última usada fica na barra.
- **Conectores:** as pontas são `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) ou um ponto solto
  `{ x, y }`, nunca outro conector. `routing` é `straight`, `curved` ou `elbow`; `label` é rich text. Estilo:
  `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` e `endArrow` (none, arrow, triangle,
  circle, diamond, as vazadas `triangle-open`, `circle-open`, `diamond-open` da UML e o pé de galinha `er-one`,
  `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` do ER). Com a ferramenta de seleção, passar o mouse num item
  mostra as âncoras; arrastar de uma desenha um conector.
- **Molduras:** uma caixa com `title` (≤ 200 caracteres) e `style.fill` (uma cor ou `none`), sem rotação, desenhada
  abaixo de todos os outros itens. Um item entra na moldura onde seu centro é solto e sai quando é arrastado para
  fora. O `order` da moldura define o lugar dela como slide; as sem `order` seguem pela posição.
- **Grupos:** só `id`, `type`, `z` e um `parent` opcional; a caixa é a dos membros. Ctrl+G e Ctrl+Shift+G.
- **Raias:** um pool com `title`, `direction` (`horizontal`: raias são linhas, `vertical`: colunas) e `lanes`
  (`{ title, size }`, tamanhos relativos, então redimensionar o pool escala as raias). Guarda os itens soltos nas
  raias; os itens de uma raia são achados pela posição. Arrastar a linha entre duas raias as redimensiona; um duplo
  clique renomeia o pool ou uma raia.
- **Imagens:** `image` (o id) e `name`. PNG, JPEG, GIF ou WebP, medidas em pé (EXIF); uma prévia WebP de até 1024 px é
  feita para as maiores, e o canvas só carrega o original quando o desenha maior que isso. Entram pelo botão da barra,
  colando ou soltando; o redimensionamento pelo canto mantém a proporção, a não ser com Shift.
- **Caneta:** `points` é uma lista plana `x0, y0, x1, y1, …` relativa à caixa do item (0 a 1), então redimensionar
  escala o traço; `stroke` e `strokeWidth`. A caneta suaviza enquanto desenha e simplifica no fim do traço; a borracha
  remove os traços inteiros que toca.

## Telas

- **Lista de quadros** (`/whiteboards`): miniaturas (a imagem do quadro), novo quadro, renomear, arquivar, excluir;
  arquivados à parte.
- **Novo quadro:** uma galeria com em branco, os modelos prontos (Brainstorm, Retrospectiva, Kanban, Plano da semana,
  Fluxograma, Organograma, Mapa mental, Processo BPMN, Diagrama de classes UML, Diagrama ER, Fluxograma
  multifuncional; nomeados pelo idioma da interface) e os do usuário, que são abertos, renomeados e excluídos dali.
- **Quadro** (`/whiteboards/:id`): a barra de ferramentas à esquerda, o painel de estilo sobre a seleção, o painel de
  molduras, o minimapa embaixo à direita (mostrado ou escondido, guardado no navegador), o cabeçalho com exportar,
  apresentar e "Salvar como modelo".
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
| V, N, R, O, D, C, F, P, E | Seleção, post-it, retângulo, elipse, losango, conector, moldura, caneta, borracha |
| Ctrl+C, Ctrl+X, Ctrl+V, Ctrl+D | Copiar, recortar, colar, duplicar |
| Ctrl+G, Ctrl+Shift+G | Agrupar, desagrupar |
| Ctrl+], Ctrl+[, Ctrl+Shift+], Ctrl+Shift+[ | Avançar, recuar, para a frente, para trás |
| Ctrl+Z, Ctrl+Shift+Z | Desfazer, refazer |
| Ctrl+A, Delete, Enter | Selecionar tudo, excluir, editar texto |
| Setas | Mover de leve |
| Espaço (segurando) | Arrastar a vista |
| +, −, 0, 1 | Aproximar, afastar, 100 %, ajustar |
| Alt (segurando) | Sem encaixe |
| Ctrl+Shift+E, Ctrl+Enter | Exportar, apresentar |
