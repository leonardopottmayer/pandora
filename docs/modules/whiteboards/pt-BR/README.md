# Módulo Quadros (Whiteboards)

> Um quadro branco próprio: um quadro infinito de formas e post-its, editado no navegador e por agentes via MCP,
> dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: Q1 a Q7 construídas** (quadros, base do motor, formas básicas e post-its, seleção, desfazer, salvar
> sozinho, tools MCP; rich text; conectores; molduras, grupos, organizar e área de transferência; imagens, caneta e
> minimapa; exportar, modo apresentação e modelos; bibliotecas de formas e raias). A documentação completa vem na etapa Q11; até lá, o [projeto](../../../projects/2026-12-06-whiteboards/README.pt-BR.md)
> e o [contrato da Q1](../../../projects/2026-12-06-whiteboards/contracts/q1-contract.md) o descrevem.

## Fatos rápidos

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`, tabelas `wbd001_board` (nome,
  contagem de itens, arquivamento, `kind` quadro ou modelo, a chave, a versão e a área da última foto), `wbd002_board_content` (o documento JSON e sua versão), `wbd003_image` (imagens
  enviadas: nome, tipo, tamanho, pixels, chaves do original e da preview) e `wbd004_file_blob` (os bytes, pelo
  `IFileStorage` compartilhado). Não depende de outro módulo.
- **Documento:** `{ "version": 1, "items": [...] }`; todo item tem `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z`
  e os campos do seu tipo. Tipos e campos desconhecidos são mantidos como estão.
- **Texto:** `text` é um subconjunto do formato de blocos do Notes: `paragraph`, `bulleted`, `numbered` (listas
  aninham em `children`, 3 níveis) e as marcas negrito, itálico, sublinhado, tachado, código, link, cor, marca-texto;
  no máximo 20.000 caracteres. Uma string simples é lida como texto puro. `align` (left, center, right) é um campo de
  estilo. A web edita com um editor TipTap próprio (`components/text/`); o canvas desenha (`engine/textLayout.ts`).
- **Conectores:** `type: "connector"` não tem `x`, `y`, `w`, `h` nem `rotation`: as pontas o posicionam. Uma ponta é
  `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) ou um ponto livre `{ x, y }`; nunca se prende a
  outro conector. `routing` (`straight`, `curved`, `elbow`) e `label` (rich text) ficam no topo do item; `style` tem
  `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` e `endArrow` (none, arrow, triangle,
  circle, diamond, os vazados `triangle-open`, `circle-open`, `diamond-open` para UML e os pés de galinha `er-one`,
  `er-zero-one`, `er-many`, `er-one-many`, `er-zero-many` para ER). Excluir um item exclui os conectores dele no mesmo passo, na web (um desfazer) e pelo MCP.
  `_add_items` aceita uma `key` por item, então uma chamada só adiciona duas formas e o conector entre elas.
- **Molduras e grupos:** um item diz em qual moldura ou grupo está com `parent`. Uma `frame` tem caixa, `title`
  (≤ 200 caracteres) e `style.fill` (uma cor ou `none`), sem rotação e sem parent; é desenhada abaixo de todos os
  outros itens. Um `group` tem só `id`, `type`, `z` e um `parent` opcional: a caixa dele é a dos membros. O parent de
  um conector só pode ser um grupo; sem ciclos; todo grupo tem um membro. Mover uma moldura move o conteúdo; excluir
  uma moldura ou um grupo exclui o conteúdo (e os conectores dele) num passo só. Na web um item entra na moldura onde
  o centro dele é solto e sai quando arrastado para fora; Ctrl+G e Ctrl+Shift+G agrupam e desagrupam.
- **Área de transferência:** copiar, recortar e colar passam pela área de transferência do sistema, os itens como
  JSON em `application/x-pandora-whiteboard` mais o texto puro, então colam entre quadros e abas; texto puro de fora
  vira um post-it. Ctrl+D e Alt+arrastar duplicam.
- **Imagens:** `type: "image"` mostra uma imagem enviada pelo id (`image`) e guarda o nome do arquivo (`name`). As
  imagens são do usuário, então qualquer quadro dele mostra o mesmo id. Envio: PNG, JPEG, GIF ou WebP, até 20 MB,
  medida em pé (EXIF); uma preview WebP de até 1024 px é feita quando a imagem é maior, e a tela só carrega o original
  quando a desenha maior que isso. Bytes que o processador ImageSharp compartilhado (`Shared.Infrastructure/Images`)
  não lê são recusados com `Whiteboards.UnsupportedImage` (422). Os bytes ainda nunca são apagados. Na web: botão da
  barra, colar ou soltar; redimensionar pelo canto mantém a proporção, a menos que o Shift esteja pressionado.
- **Caneta:** `type: "pen"` guarda um traço: `points` é uma lista plana `x0, y0, x1, y1, …` relativa à caixa (0 a 1,
  4 casas, até 5.000 pontos), então redimensionar escala o traço; `style.stroke` e `style.strokeWidth` (s, m, l). A
  caneta (P) suaviza enquanto desenha e simplifica ao terminar; a borracha (E) apaga os traços inteiros que toca.
- **Minimapa:** no canto inferior direito, mostrado ou escondido por um botão (lembrado no navegador); clicar ou
  arrastar nele move a vista.
- **Exportar** (menu do cabeçalho, Ctrl+Shift+E): o quadro inteiro, a moldura selecionada ou a seleção, com margem de
  40 unidades, sempre no tema claro. PNG a 1x, 2x ou 4x (até 8.192 px de lado), com ou sem fundo; SVG (o desenho de
  cada item no canvas gravado como elementos SVG por `engine/export/svgContext.ts`, imagens embutidas); PDF (uma
  página JPEG por moldura na ordem de apresentação, ou uma página), escrito por `engine/export/pdf.ts`.
- **Modo apresentação** (botão do cabeçalho, Ctrl+Enter): tela cheia, uma moldura por vez ajustada à tela; →, ↓,
  Espaço, Page Down, Enter ou um clique avançam, ←, ↑, Page Up, Backspace voltam, Home e End, Esc sai; só leitura, links
  abrem. O `order` de uma moldura (um número) define o lugar dela; as sem ordem vêm depois, pela posição. O painel de
  molduras as reordena arrastando (um passo de desfazer), vai até uma e a renomeia.
- **Bibliotecas de formas:** o `shape` de uma forma é `biblioteca.nome`: `basic`, `flowchart`, `org`, `mindmap`,
  `bpmn`, `uml`, `er`. O catálogo (nomes, tamanhos e cores padrão, seções) é `Domain/Shapes/shapes.json`, que os testes
  do motor também leem; `whiteboards_list_shape_libraries` o devolve. Algumas formas têm **seções**, rich text por chave
  ao lado do `text` principal (`uml.class`: `attributes`, `methods`; `er.entity`: `attributes`; `org.person`:
  `role`…), desenhadas à esquerda em compartimentos que dividem a altura pelas linhas; um duplo clique edita a que está
  sob o ponteiro. Na web o botão "Mais formas" abre as bibliotecas com busca; a última usada fica na barra.
- **Raias:** `type: "swimlane"`, um pool com `title`, `direction` (`horizontal`: raias em linhas, `vertical`: em
  colunas) e `lanes` (`{ title, size }`, até 20; tamanhos relativos, então redimensionar o pool as escala). Como uma
  moldura, guarda os itens que o citam como `parent` e é pego pelas faixas de título e pela borda; o pai dele só pode
  ser uma moldura, e ele não é slide. Na web um item solto numa raia entra nela; arrastar a linha entre duas raias as
  redimensiona; um duplo clique renomeia o pool ou uma raia; o painel de estilo troca linhas por colunas e adiciona ou
  remove a última raia.
- **Modelos:** um modelo é um quadro com `kind = template`, fora da lista de quadros. Os embutidos (Brainstorm,
  Retrospectiva, Kanban, Plano da semana, Fluxograma, Organograma, Mapa mental, Processo BPMN, Diagrama de classes UML,
  Diagrama ER, Fluxograma multifuncional; nomeados em inglês ou português pelo idioma da UI) são
  JSON em `Templates/` do projeto Application. "Novo quadro" mostra uma galeria (em branco, embutidos, os do usuário,
  que se abrem, renomeiam e excluem dali); "Salvar como modelo" fica no menu do quadro.
- **Foto:** a web guarda um PNG do quadro (até 2.048 px, tema claro), tirado quando ocioso depois de salvar (no máximo
  uma vez por minuto), ao abrir um quadro com a foto velha e ao sair com uma pendente. É a miniatura da lista e o que
  um agente vê (`whiteboards_get_board_picture`, que também recorta uma moldura e avisa quando o quadro mudou desde
  então).
- **Salvar:** a web envia o documento inteiro com a versão que leu (`PUT …/content`); versão velha responde 409
  `Whiteboards.VersionConflict`. O MCP edita item a item (adicionar, alterar, excluir) e tenta de novo uma vez num conflito.
- **REST:** `/api/v1.0/whiteboards/boards` (listar, criar, abrir, renomear, arquivar, desarquivar, excluir, salvar conteúdo);
  `/api/v1.0/whiteboards/images` (`POST` multipart com `file` e `boardId` opcional; `GET {id}` e `GET {id}/preview`
  servem os bytes ao dono, com cache imutável). Chaves de API funcionam, então um agente envia com `curl`. Criar um
  quadro aceita `templateId`; `POST boards/{id}/save-as-template`; `PUT`/`GET boards/{id}/picture` (multipart `file`,
  `version`, `x`, `y`, `w`, `h`; PNG, ≤ 2.048 px, ≤ 5 MB); `GET /api/v1.0/whiteboards/templates`.
- **MCP:** `whiteboards_list_boards`, `_get_board`, `_create_board`, `_rename_board`, `_archive_board`,
  `_unarchive_board`, `_delete_board`, `_add_items`, `_update_items`, `_delete_items`, `_align_items`,
  `_get_board_picture`, `_list_templates`, `_save_as_template`, `_list_shape_libraries` (`_create_board` aceita
  `templateId`); tópico do guia
  `whiteboards`.
- **Frontend:** `client-web/src/modules/whiteboards`. O motor (`engine/`) é TypeScript puro sobre Canvas 2D e não
  importa nada do app (uma regra do ESLint garante); fala com a página pelo `EngineHost`. Tipos de item e formas são
  registrados (`registerItemType`, `registerShape`), então um novo é uma definição.
- **Permissões:** `whiteboards.boards.*` e `whiteboards.templates.read` / `.create`, sob a feature flag `whiteboards`.
