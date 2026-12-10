# Quadros 2

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** concluído (W1 a W6, W8 e W9 construídas; W7 pulada). Início em 2026-12-09.

## Objetivo

Deixar o módulo [Quadros](../../modules/whiteboards/pt-BR/README.md) mais rápido de desenhar e melhor para diagramas,
depois do projeto [Quadros](../2026-12-06-whiteboards/README.pt-BR.md) (Q1–Q7). A lista saiu de uma pesquisa do que os
quadros brancos pagos oferecem; cada funcionalidade é desenhada e feita do nosso jeito.

## Decisões

- **As mesmas regras do primeiro projeto**: cada etapa começa pelo contrato em `contracts/`, entrega as tools MCP e
  mantém o orçamento de fluidez (60 fps num quadro de 5.000 itens, abrir em menos de 1 s).
- **Só ideias, desenho nosso.** Nada de ícones, desenhos, conteúdo de modelos, nomes ou aparência de outro produto;
  pacotes de ícones e logos vêm de fontes com licença aberta, cada um registrado com a licença.
- **Registros com visões tabela / kanban / timeline ficam fora**: isso é papel do Projects e do módulo Databases
  planejado; um quadro pode um dia mostrar os dados deles, nunca guardar dados próprios.
- Continuam fora: colaboração em tempo real, comentários, votação, diagramas gerados por IA, diagramas por código.
- **Um PR no fim** (decidido em 2026-12-09), como no primeiro projeto: um commit por etapa na `feat/whiteboards-2` e um
  PR com merge commit quando todas as etapas estiverem prontas. A `feat/whiteboards` (Q1–Q7) entra na `dev` antes.
- O inventário completo (o que o quadro tem, o que falta, o que fica fora, com tamanhos) está no
  [backlog](backlog.pt-BR.md).

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| W1 | Básico do dia a dia: item de texto avulso, mais formas básicas, travar, opacidade, alinhamento vertical do texto, fonte, copiar e colar estilo, post-it com texto que encolhe e tamanhos de post-it, medidas ao redimensionar, molduras com tamanhos prontos, fundo e vista inicial do quadro, inverter as pontas do conector | construída |
| W2 | Conectar rápido: criação rápida pelos lados do item (um clique cria uma cópia ligada), dobrar conector à mão (`waypoints`), saltos de linha onde conectores se cruzam | construída |
| W3 | Mapa mental de verdade (`Tab` filho, `Enter` irmão, layouts automáticos, recolher com contador, cor por ramo) e o mesmo layout de árvore para organograma e WBS; "adicionar filho" no MCP | construída |
| W4 | System design: ícones gerais e logos de tecnologia com licença aberta, bibliotecas de fluxo de dados, fluxo de valor e agentes de IA, modelos para os tipos de diagrama que faltam | construída |
| W5 | Quadros grandes: buscar (Ctrl F), links para um item e entre itens, camadas (esconder, travar), o quadro como lista, backup do quadro (exportar e importar o JSON) | construída |
| W6 | Itens estruturados: bloco de código com realce, grade, carta virável | construída |
| W7 | Itens vivos do Pandora no quadro (uma página do Notes, uma tarefa da Agenda, um item do Projects), só pelo host da web | pulada |
| W8 | Histórico de versões do quadro | construída |
| W9 | Docs estáveis | construída |

## Medições

W1, 2026-12-09, Chrome no painel de navegador do app desktop, `?bench=5000` com um quinto dos post-its em `auto` e um
décimo das formas com metade da opacidade, tema escuro, o quadro inteiro à vista (zoom 5%), cronometrado por quadro
via script (mediana / p95). O mesmo script no código de antes da W1, no mesmo dia, deu pan 15,0 / 26,6 ms e zoom
12,2 / 15,8 ms: a máquina estava mais lenta que nas medições da Q1, e a W1 quase não custa nada a mais.

| O quê | Resultado |
|---|---|
| Abertura | 16-26 ms |
| Pan | 15,7 / 28,4 ms (de novo: 14,9 / 23,6 ms) |
| Zoom | 11,7 / 18,5 ms |
| Arrastar o que está no centro | 11,0 / 17,0 ms |
| Digitar num post-it `auto` | não medido à parte: o editor HTML recebe as teclas; o ajuste roda uma vez, ao terminar a edição |

W2, 2026-12-09, o mesmo painel e script, `?bench=5000` agora também com saltos de linha ligados e um décimo dos
conectores dobrados para baixo da linha seguinte; o código de antes da W2 medido logo antes, do mesmo jeito (mediana /
p95):

| O quê | W2 | Antes da W2 |
|---|---|---|
| Abertura | 16-24 ms | — |
| Pan, quadro inteiro (5%, desenho barato, sem saltos) | 15,6 / 27,6 ms | 15,8 / 28,6 ms |
| Zoom, quadro inteiro | 12,4 / 19,1 ms | 10,9 / 18,1 ms |
| Pan a 41% (conectores desenhados por inteiro, saltos procurados) | 9,9 / 16,4 ms | 10,2 / 16,4 ms |
| Arrastar o quadro inteiro (Ctrl+A e arrastar) | 70,9 / 88,1 ms | 67,5 / 80,1 ms |

A W2 quase não custa nada. A linha de arrasto da W1 (11,0 / 17,0 ms) não se repetiu com este script: arrastar todos os
itens leva uns 70 ms por quadro, com ou sem a W2.

W3, 2026-12-09, o mesmo painel, `?bench=5000` agora também com um mapa mental de 500 nós à direita da grade (uma raiz,
8 tópicos, 64 subtópicos, 427 folhas), tema escuro; custo do quadro medido por script como o tempo do início do quadro
ao fim do desenho (mediana / p95):

| O quê | W3 |
|---|---|
| Abrir | 19-28 ms |
| Mover, quadro inteiro (5%) | 16,5 / 36,5 ms |
| Zoom, quadro inteiro | 11,5 / 25,7 ms |
| Arrastar a raiz do mapa mental (25%, os 499 nós vão junto) | 13,1 / 26,1 ms por quadro; o soltar, com o layout, 40 ms |
| Tab na raiz (incluir um filho, arrumar 500 nós, desenhar) | 39-56 ms |

Mover e zoom ficam na linha da W2 (o p95 um pouco maior, uma rodada só); uma mudança na árvore custa um layout dela,
bem abaixo de um décimo de segundo com 500 nós.

W4, 2026-12-09, o mesmo painel, `?bench=5000` agora também com 300 ícones abaixo da grade (metade ícones do Lucide,
metade logos, um terço com rótulo), tema escuro, mesmo script (mediana / p95):

| O quê | W4 |
|---|---|
| Abrir | 19-27 ms |
| Mover, quadro inteiro (5%) | 19,0 / 32,0 ms |
| Zoom, quadro inteiro | 12,9 / 21,3 ms |
| Mover sobre os ícones (50%) | 0,7 / 10,5 ms |
| Conjuntos de ícones (build de produção) | Lucide 358 KB, 97 KB com gzip (2.181 ícones); logos 366 KB, 148 KB com gzip (333) |
| Carregar os dois conjuntos (servidor de dev, em cache) | cerca de 3 ms; no primeiro uso o painel mostra um carregando |
| Buscar nos dois conjuntos | 0,1-0,3 ms por tecla |

Na linha da W3 (uma rodada cada); os ícones não custam nada visível, e um quadro sem ícones não carrega nenhum conjunto.

W5, 2026-12-09, o mesmo painel, `?bench=5000` agora com um a cada dois itens da grade numa segunda camada (visível) e
um a cada cinquenta com link para o seguinte: 7.777 itens ao todo, tema claro, quadro inteiro na tela (5%), mesmo
script (mediana / p95):

| O quê | W5 |
|---|---|
| Mover, quadro inteiro (5%) | 10,7 / 13,2 ms |
| Zoom, quadro inteiro | 9,8 / 10,7 ms |
| Buscar, uma tecla (`s` … `zzz`) | 4,3-6,6 ms |
| Ordem de leitura do quadro inteiro | 2,8 ms |
| Painel Lista, do clique às linhas na tela | 108 ms |
| Painel Lista, rolar 400 px | 22,6 / 35,1 ms por dois quadros de animação |
| Ocultar a camada da metade (até o quadro seguinte) | 31 ms |
| Mover / zoom com metade dos itens oculta | 4,4 / 5,2 ms, 4,3 / 4,9 ms |
| Arquivo do quadro de bancada (sem imagens) | 3,25 MB; escrito em 8 ms, lido em 7 ms |

Tudo dentro das metas (busca abaixo de 30 ms, lista abaixo de 200 ms). O envio e o salvamento da importação não foram
medidos no quadro de bancada, que nunca é salvo; num quadro de 21 itens, exportar e importar levaram bem menos de um
segundo cada.

W6, 2026-12-09, o mesmo painel, `?bench=5000` agora também com 200 blocos de código de 20 a 60 linhas (cinco
linguagens, um quarto com números de linha), 50 grades de 10 × 5 e 200 cartões que viram (metade virada) abaixo dos
ícones: 8.227 itens ao todo, tema escuro. Medido chamando `render()` num laço, não por quadro de animação (mediana /
p95):

| O quê | W6 |
|---|---|
| Mover, quadro inteiro (5%), três rodadas | 10,9 / 28,8, 10,6 / 37,1, 8,7 / 42,5 ms |
| Zoom, quadro inteiro, duas rodadas | 7,3 / 28,4, 7,3 / 40,4 ms |
| Primeiro quadro a 100% sobre blocos de código (com as cores) | 2,5 ms |
| Mover / zoom a 100% sobre blocos de código | 0,3 / 6,1 ms, 0,2 / 0,6 ms |
| Colorir os 200 blocos de uma vez (frio / em cache) | 77 ms / 0,2 ms |
| Digitar numa célula da grade (gravar, ajustar as linhas, desenhar) | 2,0 / 3,2 ms |
| highlight.js (build de produção) | 22 pedaços (núcleo e 21 gramáticas), 104 KB, 44 KB com gzip, carregados no primeiro bloco de código |

As medianas batem com as da W5; o p95 oscila mais neste laço (a coleta de lixo cai dentro dele) e não foi comparado no
mesmo laço antes da W6. Os blocos de código ganham cor ao entrar na tela, um por vez, então os 77 ms nunca rodam de uma
vez.

W8, 2026-12-10, o mesmo painel e a API local, o documento da bancada da W6 (8.227 itens, 4,0 MB de JSON) salvo num
quadro de verdade, já que o quadro de bancada nunca é salvo. Os tempos são a ida e volta do navegador, com o envio
(mediana de 5 a 7 execuções); uma versão ficava devida recuando 11 minutos as versões do quadro entre os salvamentos:

| O quê | W8 |
|---|---|
| Salvar sem guardar versão | 321 ms |
| Salvar guardando antes o documento anterior | 446 ms |
| Uma versão no banco (`pg_column_size`) | 1,07 MB (os 4,0 MB comprimidos) |
| Listar o histórico | 8 ms |
| Ler uma versão | 102 ms |
| Abrir uma versão na prévia (ler, montar o motor, primeiro quadro) | 251 ms |

A cópia custa uns 125 ms por versão guardada, no máximo uma vez a cada 10 minutos de edição; as 100 versões sem nome
limitam o histórico de um quadro assim a perto de 107 MB.

## Resultado

W1–W6 e W8 construídas e documentadas nas [docs do módulo](../../modules/whiteboards/pt-BR/README.md): texto livre,
mais formas básicas, trava e fontes; criação rápida, conectores dobrados à mão e saltos de linha; mapas mentais e
árvores pelo teclado; ícones, logos e mais três bibliotecas com sete modelos; busca, lista, links, camadas e o arquivo
do quadro; blocos de código, grades e cartões que viram; e um histórico de versões com visualização só leitura e
restauração. O MCP chegou a 18 tools, toda etapa dentro do orçamento de fluidez no quadro de 5.000 itens. A W7 (itens
vivos do Pandora no quadro) foi pulada; o que fica de fora está no [backlog](backlog.pt-BR.md#fora).
