# Quadros (Whiteboards): spec

[Resumo](README.pt-BR.md) · [English](spec.md)

## 1. Objetivo

Um quadro branco nosso, tão completo quanto os que o usuário paga hoje: um quadro infinito com formas,
post-its, rich text, conectores, frames, imagens e caneta; todo tipo de diagrama (fluxogramas,
organogramas, mapas mentais, BPMN, UML, ER, raias…), desenhado à mão com bibliotecas de formas ou gerado a
partir de código na sintaxe do Mermaid; apresentado como slides e exportado em PNG, SVG e PDF; e usado por
agentes pelo MCP tanto quanto por pessoas.

Feito do zero: motor próprio em Canvas 2D, sem biblioteca de quadro. A experiência pode se inspirar em
quadros que já existem; o visual é o do Pandora ([DESIGN.md](../../../client-web/DESIGN.md)).

É construído dentro do Pandora como qualquer módulo, mas pode virar depois um produto próprio, vendido à
parte e embutido no Pandora (§3, "Produto depois"). É feito para crescer: um tipo de item, forma ou tipo
de diagrama novo é um acréscimo isolado (§5), e plugins de usuários podem vir um dia pelos mesmos pontos
de extensão.

## 2. Escopo

Dentro: tudo o que está nas etapas da §7.

Fora, até haver necessidade:

- Colaboração em tempo real e compartilhamento (um usuário por quadro).
- Comentários, votação, cronômetro.
- Desenho pensado para toque em tablets (mouse e trackpad primeiro; só arrastar e zoom básicos no toque).
- Plugins de usuários: os registros (§5) são o ponto que eles usariam, mas não há carregamento de
  plugins, isolamento nem loja.

## 3. Decisões

| Assunto | Decisão |
|---|---|
| Módulo | Módulo novo **Whiteboards** ("Quadros" na interface), prefixo de tabela `wbd`. Não "Boards": o módulo [Projects](../2026-12-06-projects-module/README.pt-BR.md) usa essa palavra para os quadros Kanban. |
| Produto depois | O motor (`modules/whiteboards/engine`) não importa nada do Pandora: nem código do app, nem antd, nem i18n, nem o cliente de queries. O Pandora fala com ele por uma interface de hospedeiro (§5). O módulo do backend não depende de nenhum outro módulo, só do núcleo compartilhado e do tars. Separar depois é mover pastas, não reescrever. |
| Extensível por desenho | Tipos de item, formas e tipos de diagrama do código → quadro são **registrados**, nunca tratados num `switch` no núcleo. Acrescentar um é uma definição num lugar só, e os que vêm prontos são registrados do mesmo jeito que um plugin seria. |
| Agente primeiro | Toda etapa entrega as tools MCP do que constrói, para um agente usar o quadro desde a Q1, e o modelo JSON é exercitado por um segundo cliente desde o começo. |
| Desenho | **Canvas 2D, motor próprio.** Escolhido no lugar de SVG/HTML pelo espaço para crescer em quantidade de itens. Custos aceitos: saber o item sob o mouse, layout e edição de texto, telas de alta densidade e um segundo desenhador para exportar SVG, tudo nosso. |
| Modelo primeiro | O quadro é um documento JSON (§4). O motor lê e muda o modelo por comandos; o canvas só desenha. O exportador SVG, o conversor de código e o MCP trabalham sobre o mesmo modelo. |
| Rich text | Desde a primeira etapa de texto: negrito, itálico, sublinhado, tachado, código, link, cor e destaque em partes do texto, mais listas com marcador e numeradas. O formato inline reaproveita os trechos de texto do Notes (`{ text, marks }`, [blocos](../../modules/notes/pt-BR/blocks.md)), sem comentários. |
| Edição de texto | Durante a edição, um editor HTML fica exatamente sobre o item; ao sair, o canvas desenha o texto de novo com o nosso layout. Os dois precisam quebrar as linhas igual, para o texto não pular. |
| Diagramas | Dois caminhos, os dois crescendo com o tempo. **À mão**: bibliotecas de formas (fluxograma, organograma, mapa mental, BPMN, UML, ER, raias) e um template para cada. **Por código**: sintaxe do Mermaid, um tipo de diagrama por vez: fluxograma primeiro, depois sequência, classes, estados, ER, mapa mental e organograma (um fluxograma em árvore). |
| Código → quadro | **Leitores próprios em C#**; a biblioteca do Mermaid não é usada. Um leitor e um layout por tipo de diagrama, registrados pela primeira palavra do diagrama (`flowchart`, `sequenceDiagram`…). Os nossos extras entram pelo que o Mermaid já tem (`style`, `classDef`, `:::classe`, `A@{ shape: … }`, comentários `%%`), para o nosso código continuar sendo Mermaid válido. |
| Layout automático | **MSAGL** (Microsoft Automatic Graph Layout, MIT) calcula posições dos diagramas em grafo (fluxograma, classes, estados, ER); sequência, mapa mental e árvores usam layouts próprios e pequenos. O quadro continua nosso. |
| Onde roda o código → quadro | **No backend**, para o MCP usar sem navegador; o web chama o mesmo endpoint. |
| Apresentação | Frames são slides: o modo apresentação mostra os frames em ordem, em tela cheia, passando com as setas e o mouse, com a ordem editável. |
| Salvar | Salva sozinho alguns segundos depois de uma mudança, o documento inteiro com número de versão (concorrência otimista). `ponytail:` salvar o documento inteiro; mandar só as mudanças se quadros grandes ficarem lentos para salvar. |

## 4. Modelo do quadro

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 3,
      "style": { "fill": "yellow" },
      "text": [{ "type": "paragraph", "content": [{ "text": "Ideia", "marks": [{ "type": "bold" }] }] }] },
    { "id": "…", "type": "shape", "shape": "bpmn.task", "x": 300, "y": 0, "w": 160, "h": 80,
      "rotation": 0, "z": 4, "style": { "fill": "blue" }, "text": [/* rich text */] },
    { "id": "…", "type": "connector",
      "from": { "item": "…", "anchor": "right" }, "to": { "item": "…", "anchor": "auto" },
      "routing": "elbow", "label": [/* rich text */], "style": { "endArrow": "triangle" } }
  ]
}
```

- **Tipos de item**: `shape`, `sticky`, `text`, `connector`, `frame`, `image`, `pen`, `group`. Cada tipo
  tem os próprios campos além dos comuns.
- **Formas** têm nome de uma biblioteca, com namespace: `basic.rectangle`, `basic.diamond`,
  `flowchart.decision`, `bpmn.task`, `uml.class`, `org.person`… Uma forma define o contorno, os pontos de
  ancoragem e onde vai o texto.
- Todo item tem id estável, posição, tamanho, rotação e ordem (`z`). Frames e grupos listam os filhos; a
  ordem de slide de um frame é um campo do frame.
- Conectores apontam para itens (`from`/`to` com um ponto de ancoragem), não para coordenadas: mover uma
  forma arrasta os conectores junto, e o código consegue gerá-los.
- Cores são tokens ou nomes da paleta do Pandora, não hex, para os quadros seguirem o tema; hex
  personalizado é permitido.
- **O desconhecido é mantido**: um item de tipo ou forma que o motor não conhece (de uma versão mais nova,
  de um plugin futuro) fica como está, desenhado como uma caixa de marcação e salvo de volta sem mudança.
- `version` é a versão do formato; uma mudança de formato vem com uma migração no front.

## 5. Motor (client-web)

Em `client-web/src/modules/whiteboards/engine`, TypeScript puro sem React:

| Parte | Faz |
|---|---|
| Interface de hospedeiro | O que o motor precisa de fora, passado na partida: cores e fontes do tema, carregar imagens, salvar o documento, abrir um link. O Pandora é um hospedeiro; um produto à parte seria outro. |
| Registro de tipos de item | Uma definição por tipo de item, na própria pasta: campos padrão, desenhar, item sob o ponto, limites, pontos de ancoragem, onde vai o texto, regras de redimensionar, exportar SVG, e o que a barra de ferramentas e o painel de estilo oferecem para ele. O núcleo percorre o registro; nunca cita um tipo pelo nome. |
| Registro de formas | Uma definição por forma (contorno, pontos de ancoragem, área do texto), agrupadas em bibliotecas. Uma forma nova, ou uma biblioteca inteira, é uma lista de definições. |
| Modelo e comandos | Toda mudança é um comando (adicionar, mover, redimensionar, mudar estilo, editar texto, reordenar, agrupar…) com o inverso. Desfazer e refazer percorrem a pilha. Os comandos são genéricos sobre os campos do item, então um tipo novo não precisa de comando novo para ser movido, estilizado ou apagado. |
| Viewport | Arrastar, zoom (no cursor), coordenadas tela ↔ quadro, telas de alta densidade. |
| Desenhador | Desenha só o que está na tela, item a item pelo registro, depois a seleção e as alças. |
| Item sob o ponto | Qual item está sob um ponto, dentro de formas, perto de linhas e curvas, numa seleção em área, pelo índice espacial (§6). |
| Layout de texto | Quebra o rich text em linhas com a medição de texto do canvas; o mesmo código posiciona o editor HTML. |
| Rota dos conectores | Reto, curvo e em ângulo (ortogonal, desviando das duas formas das pontas). |
| Exportador SVG | Desenha o mesmo modelo em SVG, pela exportação SVG de cada tipo. |

O React envolve o motor: barra de ferramentas, painel de estilo, lista de quadros, o editor de texto
sobreposto, o modo apresentação. A barra e o painel de estilo são montados a partir dos registros, então
um tipo novo aparece sem mexer neles.

Acrescentar um tipo de item é: uma pasta em `engine/items/<tipo>/` com a definição, os testes, os textos
de i18n e a descrição para o MCP; e registrá-lo numa lista. O mesmo vale, menor, para uma forma ou uma
biblioteca de formas.

Modelo, comandos, registros, layout de texto, item sob o ponto e rotas são cobertos com Vitest; o que o
canvas mostra é conferido no navegador.

## 6. Fluidez

O quadro nunca pode parecer travado. Estas metas fazem parte do "pronto" de toda etapa do motor (Q1–Q5).

### Metas

Medidas num quadro gerado com **5.000 itens** (formas, post-its com rich text, conectores), no Chrome na
máquina do usuário:

| Ação | Meta |
|---|---|
| Arrastar o quadro, zoom, arrastar um ou vários itens, redimensionar | 60 quadros por segundo (no máximo 16 ms por quadro), sem engasgo visível |
| Digitar num item | Cada tecla aparece na hora; o item se reorganiza no mesmo quadro |
| Abrir o quadro | Utilizável em menos de 1 s |
| Salvar sozinho, desfazer, refazer | Nunca congelam o quadro |

Uma etapa que não bate a meta não está pronta.

### Como

- **Desenhar só quando algo mudou**, no `requestAnimationFrame`, nunca em loop nem a cada evento do
  mouse.
- **Duas camadas de canvas**: a cena e, por cima, a camada de interação (seleção, alças, o item sendo
  arrastado, guias). Arrastar redesenha a camada de cima; a cena só é redesenhada quando muda.
- **Só o que está na tela** (culling), com **índice espacial** desde a Q1, para desenhar e para achar o
  item sob o mouse.
- **Nível de detalhe**: com zoom bem afastado, texto vira linhas e itens pequenos viram formas simples.
- **Layout de texto em cache**: as linhas de um item são calculadas quando o texto, a largura ou o
  estilo mudam, não a cada quadro.
- **Desenhos em cache**: itens caros de desenhar (rich text, traços de caneta) ficam guardados como
  imagem e só são redesenhados quando eles ou o nível de zoom mudam.
- **Salvar fora do caminho quente**: o documento é serializado quando o quadro está parado, e num Web
  Worker se medir lento.
- **Comandos guardam inversos pequenos**: desfazer guarda o que mudou, nunca uma cópia do quadro.

### Conferência

- Um gerador de quadros (5.000 itens, e um de estresse com 20.000) fica junto dos testes do motor.
- Ao fim de cada etapa do motor, as metas são medidas com o painel de desempenho do navegador e os
  números vão para o README do projeto.

## 7. Etapas

Toda etapa também entrega as tools MCP do que constrói, com testes de integração.

| Etapa | O quê | MCP | Pronta quando |
|---|---|---|---|
| Q1 | Módulo (backend: lista de quadros, documento do quadro, versão; web: lista e página do quadro). Motor: interface de hospedeiro, registros de tipos e de formas, viewport, desenhador, formas básicas e post-its com texto simples, seleção (clique, área, vários), mover, redimensionar, girar, apagar, desfazer/refazer, salvar sozinho | Listar, ler (itens como texto), criar, renomear, arquivar quadros; adicionar, mover, mudar estilo e apagar itens | Um quadro é criado, preenchido e reaberto igual; desfazer/refazer em toda ação; um agente preenche um quadro; testes do motor; metas da §6 batidas |
| Q2 | Rich text em todo item com texto: marcas, listas, o editor sobreposto, atalhos de teclado | Editar o texto de um item (rich text) | O texto edita e volta igual; nada pula entre editar e desenhar; testes de layout; metas da §6 batidas |
| Q3 | Conectores: presos aos itens, reto/curvo/em ângulo, pontas de seta, rótulos com rich text, rota refeita quando os itens mexem | Ligar dois itens, editar ou tirar um conector | Mover uma forma mantém os conectores certos; testes de rota; metas da §6 batidas |
| Q4 | Frames, grupos, ordem, alinhar e distribuir, guias de encaixe, copiar/colar (no quadro e entre quadros), duplicar, atalhos | Frames e grupos, alinhar | Metas da §6 batidas |
| Q5 | Imagens (enviar, colar, arrastar; guardadas como as mídias do Notes), caneta, minimapa | Adicionar uma imagem de um arquivo enviado | Metas da §6 batidas, com imagens e traços de caneta no quadro de teste |
| Q6 | Exportar PNG, SVG e PDF (quadro inteiro, um frame, a seleção); modo apresentação (frames como slides); templates (alguns prontos, e "salvar quadro como template") | Exportar um quadro ou um frame; criar a partir de um template | As exportações batem com o quadro; um quadro é apresentado frame a frame |
| Q7 | Bibliotecas de formas: fluxograma, organograma, mapa mental, BPMN, UML, ER, raias; um template para cada | As formas já são nomeadas pela biblioteca | Cada biblioteca desenha, exporta e conecta como as formas básicas |
| Q8 | Código → quadro, fluxograma: leitor em C# (nós, formas, arestas, rótulos, direção, `style`/`classDef`, `@{ shape }`), layout MSAGL, endpoint que adiciona o resultado num frame do quadro; "Colar código" no web | **Adicionar um diagrama a partir de código** | Testes do leitor; um fluxograma colado no web, ou mandado por um agente, vira itens editáveis |
| Q9 | Mais tipos de diagrama por código, um por vez, cada um com leitor e layout: sequência, classes, estados, ER, mapa mental, organograma | A mesma tool, mais tipos | Testes de leitor e de layout por tipo |
| Q10 | Conjuntos OData do módulo | — | Testes de integração do OData; o Claude Code desenha um diagrama num quadro no staging |
| Q11 | Docs estáveis | — | Docs do módulo (visão geral, arquitetura, modelo de dados, API, status) e o índice |

O primeiro quadro usável no dia a dia sai depois da Q1–Q3. Os tipos da Q9 podem ser feitos em qualquer
ordem, conforme a necessidade.

## 8. Backend

- Tabelas (a detalhar na Q1): `wbd001_board` (nome, arquivado, miniatura, datas), `wbd002_board_content`
  (o documento em `jsonb`, versão), e na Q5 os blobs de imagem como as mídias do Notes; na Q6 os
  templates.
- O módulo depende só do núcleo compartilhado e do tars, nunca de outro módulo (§3, "Produto depois").
- Os leitores de diagrama são registrados pela primeira palavra do diagrama; o endpoint e a tool MCP
  escolhem o leitor pelo código, então um tipo novo não precisa de endpoint nem tool nova.
- As tools MCP que mudam um quadro passam pela mesma atualização de documento da API, com a mesma
  checagem de versão, para um agente e uma aba aberta no navegador não se sobrescreverem em silêncio.
- Permissões: `whiteboards.boards.read/create/update/delete`, e `whiteboards.templates.*` na Q6.
- Histórico de versões do quadro (como nas páginas do Notes) fica para depois; o número de versão do
  documento é só para concorrência.

## 9. Docs estáveis a atualizar (Q11)

- `docs/modules/whiteboards/` com README, tópicos em `en/` e `pt-BR/`, como todo módulo, incluindo como
  acrescentar um tipo de item, uma biblioteca de formas e um tipo de diagrama.
- O [índice da documentação](../../README.md); [servidor MCP](../../architecture/pt-BR/mcp-server.md) (as
  tools novas); o doc de OData se já existir.
- O README deste projeto e o [índice de projetos](../README.pt-BR.md).
