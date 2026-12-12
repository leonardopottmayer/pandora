# Quadros: básico do quadro (W1)

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11).

A primeira onda da [paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): o que deixa todo
diagrama mais rápido de desenhar. Quase tudo existia na branch abandonada `feat/whiteboards-2` e foi portado para o
motor reconstruído.

## Escopo

| Funcionalidade | Comportamento |
|---|---|
| Adição rápida | Um post-it, forma ou texto selecionado mostra um ponto fora de cada lado. Um clique no ponto põe uma cópia (mesmo tipo, tamanho e estilo, sem texto) daquele lado, depois dos itens no caminho, conectada a ele, e começa o texto. Arrastar a partir do ponto desenha um conector. |
| Encaixe | Mover itens encaixa as bordas e o centro da seleção nas bordas e centros dos itens à vista, a até 6 pixels de tela, e desenha uma guia. Alt move livre. |
| Copiar e colar estilo | Ctrl+Alt+C guarda o estilo do primeiro item selecionado; Ctrl+Alt+V aplica na seleção, cada item só nos campos que seu tipo aceita. Um passo de desfazer. |
| Saltos de linha | Com `lineJumps` do quadro ligado, um conector reto ou em cotovelo desenha um pequeno arco onde cruza um conector de baixo. |
| Fundo e vista inicial | As configurações do quadro (barra de cima) escolhem a cor de fundo e salvam a vista atual como a de abertura, ou a limpam; também ligam os saltos de linha. |
| Links entre itens | Qualquer item pode ter um `link`: um endereço da web ou outro item do quadro. Uma pequena marca aparece no canto de cima à direita; um clique abre o endereço numa aba nova ou mostra o item. |
| Modos da caneta | A caneta tem quatro modos: caneta, marca-texto (largo e transparente), borracha (apaga os traços que toca) e laço (seleciona o que circula). Caneta e marca-texto têm cor. |

## Decisões

- **D1.** O link é um campo do item (`link`), não uma marca de texto rico, para formas sem texto também terem. Um link
  para um item é escrito `item:<id>`; um para um item que saiu do quadro não faz nada.
- **D2.** A borracha apaga traços inteiros, não pedaços (a borracha de objeto do Miro). Só traços da caneta.
- **D3.** O encaixe vale ao mover, não ao redimensionar. Guias de espaçamento igual ficaram de fora.
- **D4.** O marca-texto é um traço da caneta com `highlight: true`: três vezes mais largo e com 40% de opacidade.
- **D5.** As configurações do quadro não são passos de desfazer (como antes); salvam com o quadro.

## Mudanças no documento

- Item: `link` opcional (endereço `http`, `https` ou `mailto`, ou `item:<id>`, até 2.000 caracteres).
- `data` do `pen`: `highlight` opcional (true ou false).
- Nada muda em `board` (`background`, `view` e `lineJumps` já eram aceitos).

## Resultado

- Backend: o item aceita `link`, o `data` do `pen` aceita `highlight` (6 + 2 testes novos de documento).
- Web: o motor desenha o fundo (com ou sem pontos), abre em `board.view`, faz os saltos de linha, encaixa ao mover com
  guias, mostra os pontos de adição rápida e as marcas de link, e tem os quatro modos da caneta. O menu de mais ações
  do quadro guarda as configurações; a barra de estilo tem o botão de link e copiar/colar estilo.
- Conferido no navegador: fundo, saltos de linha, os dois tipos de link, adição rápida, encaixe com e sem Alt,
  copiar e colar estilo, borracha, marca-texto, laço, salvar a vista inicial. Digitar na cópia da adição rápida não foi
  conferido (a digitação simulada não chega ao editor).
- Para depois: encaixe ao redimensionar, guias de espaçamento igual, prévia da cópia ao passar o mouse no ponto, uma
  tool MCP para as configurações do quadro.
