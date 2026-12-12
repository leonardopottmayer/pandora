# Quadros: paridade com o Miro

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** planejado (2026-12-11). Nada decidido nem construído ainda.

Tudo o que o Miro oferece e os Quadros do Pandora não, separado em pedaços de trabalho, para escolhermos a ordem. A
meta definida pelo usuário: trazer o máximo possível do Miro — funcionalidades, personalização e todo tipo de
diagrama.

Fontes: a [pesquisa do Miro](../../../../miro-research/README.pt-BR.md) de 2026-12-09 (todos os pacotes de formas,
1.225 templates de diagrama) e uma segunda passada em 2026-12-11 no próprio Miro: as categorias da biblioteca pública
de templates, a galeria de templates dentro do quadro, a lista de ferramentas do "+" e a galeria de wireframes. O que
a segunda passada coletou está no [anexo](README.md#appendix-collected-on-2026-12-11) (em inglês).

## Onde estamos

| Área | Pandora hoje | Miro |
|---|---|---|
| Tipos de item | nota, texto, forma, conector, moldura, grupo, raias, imagem, caneta, ícone, código, grade, cartão de virar, tabela de banco, diagrama de sequência, gráfico; árvores e mapas mentais a partir de qualquer nó | o mesmo, mais tabelas/kanban/timeline/matriz (um conjunto de dados, várias visões), documento, slides, mapa de jornada, cartão de usuário, pessoas, componentes de wireframe, adesivos, embeds, atividades do Engage |
| Formas | 98 em 10 pacotes (basic 21, fluxograma 17, BPMN 13, UML 13, VSM 8, DFD 6, IA 6, ER 5, mapa mental 3, organograma 3) | 4.697 em 23 pacotes (fluxograma 54, BPMN 71, UML 53, AWS 816, Azure 714, Cisco, GCP, Kubernetes…) |
| Ícones | Lucide (2.181), logos do Simple Icons (333) | ícones gerais (482 em 64 temas), logos de tecnologia (404), os ícones de wireframe |
| Templates | 24 do sistema, um por tipo de diagrama | mais de 7.000 na biblioteca pública (quase todos da comunidade), uns 150 do próprio Miro na galeria do quadro |
| Quadro | busca, minimapa, apresentação, exportar PNG/SVG/PDF, histórico, atalhos no `?` | também cor de fundo, visão inicial, tamanhos ao redimensionar, encaixe, camadas, links entre itens, copiar/colar estilo, contorno de acessibilidade |

## O que falta

Esforço: **P** um dia ou menos, **M** alguns dias, **G** um projeto à parte (spec, etapas).

### 1. Edição no quadro

| Funcionalidade | Esforço | Nota |
|---|---|---|
| Adição rápida: pontos nos lados do item selecionado; um clique cria uma cópia já conectada e começa o texto | M | O jeito mais rápido de desenhar um fluxo à mão |
| Encaixe e guias de alinhamento ao arrastar (bordas, centros, espaçamento igual) | M | Hoje só a rotação encaixa (15°) |
| Tamanho e posição mostrados ao redimensionar e mover | P | O tamanho já aparece ao redimensionar |
| Copiar e colar estilo | P | |
| Saltos de linha onde conectores se cruzam | P | `board.lineJumps` já está no documento |
| Cor de fundo do quadro e visão inicial | P | Já estão no documento, não são desenhados |
| Links entre itens: um link para outro item ou moldura que leva até ele | P | Links em texto já existem |
| Borracha, borracha de objeto e laço para a caneta; marca-texto | P | |
| Desenho inteligente: um traço da caneta vira forma | M | |
| Camadas: camadas com nome para esconder e travar conteúdo | M | |
| Tags em notas, informações do item (criado e alterado quando) | P | |
| Bloco de notas: várias notas de uma vez, uma por linha colada | P | |
| Adesivos e emojis como itens | P | Precisa de um conjunto aberto (OpenMoji, Twemoji) |
| Mapa mental: uma ferramenta na barra e os seis layouts do Miro | P | Temos três layouts (direita, dois lados, para baixo) e nenhuma ferramenta |

### 2. Tipos de item novos

| Funcionalidade | Esforço | Nota |
|---|---|---|
| Registros com visões: tabela, kanban por status, timeline, matriz 2×2 | G | Um conjunto de dados com campos tipados (texto, número, seleção, data, pessoa, tags); o maior "formato" do Miro |
| Gantt: tarefas com datas, barras num eixo de tempo, dependências, marcos | M | Pode ser a visão de timeline dos registros |
| Slides: molduras como slides com notas do apresentador e layouts de slide | M | O modo apresentação já percorre as molduras |
| Documento no quadro: uma página com os blocos do Notes | M | Reaproveita o editor do Notes |
| Mapa de jornada: etapas × faixas (ações, pensamentos, curva de emoção, dores) | M | Um item montado, como o diagrama de sequência |
| Mapa de histórias de usuário: atividades, passos, histórias por release | M | |
| Cartão de usuário e pessoas (nome e foto) | P | |
| Componentes de wireframe: telas, botões, campos, listas suspensas, steppers, caixas de seleção, rádios, alternâncias, controles deslizantes, estilos de texto; e blocos (calendário, diálogo, login, tabela, carrossel, abas, rodapé, navegação lateral, chat) | M | Como um pacote `wireframe` de formas, mais alguns blocos montados |
| Embeds (YouTube, Figma, páginas web) | M | Um item com iframe ao vivo; precisa de uma lista de sites permitidos |

### 3. Pacotes

| Pacote | Esforço | Nota |
|---|---|---|
| Mais formas de fluxograma, BPMN e UML (o Miro tem 54, 71 e 53) | M | Completar as notações: eventos/gateways/dados do BPMN, atividade/componente/implantação da UML |
| Nuvem: AWS, Azure, Google Cloud, Kubernetes | M | Cada fornecedor publica seus ícones para diagramas de arquitetura; conferir a licença de cada um antes |
| Balões, conectores e ER (notação de Chen) | P | |
| Ícones gerais por tema (64 temas no Miro) | P | O Lucide cobre quase tudo; um índice por tema ajudaria a achar |
| Rede (estilo Cisco), elétrica, engenharia de processos | M | Nicho; um conjunto aberto primeiro (os do draw.io são Apache 2.0) |

### 4. Diagramas a partir de código e arquivos

| Funcionalidade | Esforço | Nota |
|---|---|---|
| Mermaid → quadro: fluxograma, sequência, classes, ER primeiro | G | Q8/Q9 do primeiro projeto, adiadas |
| Importar do draw.io | G | |
| Diagrama a partir de texto pelo Assistente | M | As tools do MCP já escrevem quadros; uma caixa "descreva" no quadro as chamaria |

### 5. Templates (sem código novo)

A maioria dos templates do Miro são quadros feitos de notas, formas, molduras, tabelas e texto, que já temos. Uns 60
valem a pena, por área:

- **Reuniões e workshops:** pauta, ata, team charter, quebra-gelos, mural de kudos.
- **Retrospectivas:** start-stop-continue, 4Ls, rose-bud-thorn, sailboat, starfish, mad-sad-glad.
- **Ideação:** brainwriting, crazy 8s, SCAMPER, diagrama de lótus, matriz how-now-wow, brainstorming reverso,
  diagrama de afinidade, mood board, mapas de aranha, de bolhas e de círculos.
- **Pesquisa e design:** persona, mapa de empatia, jornada do cliente, service blueprint, storyboard, fluxo de usuário,
  mapa do site, 5 porquês, causa raiz, plano de teste de usabilidade.
- **Ágil:** kanban, sprint planning, PI planning, daily, backlog de produto, mapa de histórias, roadmap de produto,
  lean canvas, definição de pronto.
- **Estratégia:** SWOT, business model canvas, OKRs, OGSM, matriz de Ansoff, matrizes de impacto-esforço e de
  prioridade, RACI, matriz de risco, mapa de stakeholders, matriz de decisão, análise de gap, árvore de KPIs, mapa
  estratégico, mapa perceptual, loop causal, loop OODA, árvore de falhas, 5S.
- **Apresentações:** layouts de slide (título, seção, pauta, citação, métricas, linha do tempo, time, três colunas,
  imagem e texto, matriz, Venn), quando houver slides.
- **Wireframes:** telas de celular, tablet e desktop, quando houver o pacote de wireframe.

### 6. Correções no que já existe

- A linha de um galho da árvore some quando só o pai está na tela.
- As telas de liberação de pacotes no Admin esperam um pacote pago; pacotes do usuário não têm upload.

### Fora

Exige várias pessoas no quadro ao mesmo tempo, que o Pandora não tem: comentários, reações, votação, timer, cursores,
presença, atividades do Engage (enquetes, quizzes, nuvem de palavras), Talktrack, modo privado, compartilhamento.
Os fluxos de IA, as imagens por IA e a prototipagem paga do Miro também ficam de fora.

## Ordem proposta

| Onda | O quê | Por que antes |
|---|---|---|
| W1 ([feito](../2026-12-11-whiteboards-canvas-basics/README.pt-BR.md)) | Básico do quadro: adição rápida, encaixe e guias, tamanhos ao redimensionar, copiar/colar estilo, saltos de linha, fundo e visão inicial, links entre itens, borracha/laço da caneta | Todo diagrama fica mais rápido de desenhar; tudo P ou M |
| W2 ([feito](../2026-12-11-whiteboards-workshop-templates/README.pt-BR.md)) | Templates: os ~60 acima que não pedem item novo | O maior salto visível com menos código |
| W3 ([feito](../2026-12-11-whiteboards-packs/README.pt-BR.md)) | Pacotes: fluxograma/BPMN/UML completos, nuvem (AWS, Azure, GCP, Kubernetes), componentes de wireframe | Diagramas de arquitetura e de interface |
| W4 ([feito](../2026-12-11-whiteboards-records/README.pt-BR.md)) | Registros com visões (tabela, kanban, timeline/Gantt, matriz) | O maior pedaço sozinho; transforma quadros em ferramenta de planejamento |
| W5 ([feito](../2026-12-11-whiteboards-formats/README.pt-BR.md)) | Slides, documento, mapa de jornada, mapa de histórias, adesivos, camadas | Formatos que se apoiam em W1–W4 |
| W6 ([feito](../2026-12-11-whiteboards-import/README.pt-BR.md)) | Importar Mermaid e draw.io (diagrama a partir de texto livre ficou de fora) | Código e arquivos entrando |
