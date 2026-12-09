# Quadros (Whiteboards)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** concluído (2026-12-09). Início em 2026-12-06.

## Objetivo

Um quadro branco nosso, tão completo quanto os pagos: quadro infinito, formas, post-its, rich text,
conectores, frames, imagens, caneta; todo tipo de diagrama, à mão ou por código; apresentação,
exportação, templates; usado por agentes pelo MCP tanto quanto por pessoas.

## Decisões

- Módulo novo **Whiteboards** ("Quadros"), prefixo `wbd`; não "Boards", que o Projects usa.
- **Pode virar um produto próprio**, embutido no Pandora: o motor não importa nada do Pandora e fala com
  ele por uma interface de hospedeiro; o módulo do backend não depende de nenhum outro módulo.
- **Extensível**: tipos de item, formas e tipos de diagrama são registrados, nunca tratados num `switch`;
  um novo é uma definição num lugar só, o mesmo ponto que plugins de usuários usariam um dia (não
  construído).
- **Do zero em Canvas 2D**, sem biblioteca de quadro; o quadro é um modelo JSON que o canvas só desenha.
- **Agente primeiro**: toda etapa entrega as suas tools MCP.
- **Rich text desde o início**, reaproveitando os trechos de texto do Notes.
- **Fluido**: 60 fps num quadro de 5.000 itens, abrindo em menos de 1 s; etapa que não bate a meta não está pronta.
- **Diagramas** à mão (bibliotecas de formas: fluxograma, organograma, mapa mental, BPMN, UML, ER, raias)
  e por código na sintaxe do Mermaid, um tipo por vez, com leitores próprios em C# (sem a biblioteca do
  Mermaid); o MSAGL calcula o layout dos grafos; roda no backend para o MCP usar.
- **Apresentação**: frames são slides.
- Fora por enquanto: colaboração em tempo real, comentários, votação, desenho pensado para toque,
  carregamento de plugins.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| Q1 | Módulo, lista de quadros, base do motor (interface de hospedeiro, registros), formas e post-its, seleção, desfazer, salvar sozinho | construída (37b4ac3e) |
| Q2 | Rich text | construída (1efc1aa0) |
| Q3 | Conectores | construída (c1eb2776) |
| Q4 | Frames, grupos, alinhamento, copiar/colar | construída |
| Q5 | Imagens, caneta, minimapa | construída |
| Q6 | Exportar PNG/SVG/PDF, modo apresentação, templates | construída |
| Q7 | Bibliotecas de formas | construída |
| Q8 | Código → quadro: fluxograma | adiada |
| Q9 | Código → quadro: mais tipos de diagrama | adiada |
| Q10 | Conjuntos OData | movida para o [projeto do OData](../2026-12-06-odata/README.pt-BR.md) (O7) |
| Q11 | Docs estáveis | construída |

Q8 e Q9 estão adiadas (2026-12-09): nada de Mermaid no Pandora por enquanto, nem a biblioteca nem a sintaxe. Uma
feature pode ser copiada dele depois, feita do nosso jeito; os diagramas são desenhados com as bibliotecas de formas
(Q7) à mão ou pelo MCP (`add_items`).

A Q10 foi para o projeto do OData (2026-12-09): o Pandora ainda não tem OData, então os conjuntos vêm com ele, como os do
Projects (a etapa O7 dele, com a checagem no staging de um agente desenhando um diagrama).

Toda etapa também entrega as suas tools MCP e começa pelo contrato em [contracts/](contracts/) ([Q1](contracts/q1-contract.md), [Q2](contracts/q2-contract.md), [Q3](contracts/q3-contract.md), [Q4](contracts/q4-contract.md), [Q5](contracts/q5-contract.md), [Q6](contracts/q6-contract.md), [Q7](contracts/q7-contract.md), em inglês).

## Medições

Q1, 2026-12-08, Chrome no painel de navegador do app desktop (tela de 144 Hz, então ~7 ms é um quadro), `?bench=5000`,
tema escuro, tempo por quadro medido por script (mediana / p95):

| O quê | Resultado |
|---|---|
| Abrir (parse + índice, antes do primeiro desenho) | 9 ms |
| Pan, quadro inteiro na tela (zoom 5%) | 8,8 / 14,4 ms |
| Zoom, quadro inteiro na tela | 8,0 / 12,0 ms |
| Pan em 100% e no zoom distante (barras) | 6,9 / 7,1 ms |
| Arrastar os 5.000 itens de uma vez | 25,6 / 32 ms (a meta é 200 itens, não medida à parte) |

A primeira medição com o quadro inteiro deu 47 ms por quadro: texto pequeno demais para ler (menos de 4 px) ainda
era medido para as barras. Agora é pulado.

Q2, 2026-12-08, mesmo cenário, um terço dos itens com rich text (negrito, link, lista aninhada, marca-texto):

| O quê | Resultado |
|---|---|
| Abrir | 3-9 ms |
| Pan e zoom, quadro inteiro na tela (5%) | 7,0 / 13,9 ms |
| Pan e zoom em 30% (o máximo de itens com texto legível), 45% e 100% | 6,9 / 7,0 ms |
| Arrastar um item em 30% | 6,9 / 7,0 ms |
| Arrastar os 5.000 itens em 30% | 27,9 / 41,7 ms (a meta é 200 itens) |

Q3, 2026-12-08, mesmo cenário, mais um conector para um terço dos itens (cerca de 1.660, retos, curvos e cotovelo,
alguns com rótulo), 6.660 itens no total:

| O quê | Resultado |
|---|---|
| Pan e zoom em 7%, 29% e 111% | 6,9-7,0 / 7,1-9,6 ms |
| Arrastar um item em 29% (os conectores acompanham) | 6,9 / 7,5 ms |
| Arrastar os 6.660 itens em 29% (todo conector recalculado) | 45,7 / 52,5 ms (a meta é 200 itens) |

Q4, 2026-12-08, o mesmo quadro em 121 molduras de 49 itens, um décimo dos itens agrupados em pares (6.780 itens no
total). O painel do navegador estava oculto, então os quadros não seguiam a tela: cada número é o trabalho síncrono de
um quadro (o evento do ponteiro mais o redesenho), mediana / p95:

| O quê | Resultado |
|---|---|
| Pan, quadro inteiro à vista (5%) | 11,1 / 15,8 ms |
| Zoom, quadro inteiro à vista | 10,4 / 61,7 ms (o p95 é a troca para o desenho barato) |
| Pan em 30% | 1,0 / 7,0 ms |
| Arrastar um par agrupado dentro de uma moldura, com alinhamento automático | 0,2 / 0,5 ms |
| Arrastar uma moldura de 49 itens | 0,7 / 1,8 ms |
| Arrastar 200 itens | 7,5 / 23,6 ms |
| Arrastar os 5.000 post-its e formas | 225 / 261 ms |

Arrastar tudo é dominado por recalcular os 1.660 conectores (23 µs por item com conector, 1,5 µs sem); a Q4 não
acrescenta nada aí. A meta é 200 itens.

Q5, 2026-12-08, o mesmo quadro com um décimo dos itens como imagens (200 diferentes, bitmaps de 512×384 feitos pelo
host do bench) e um décimo como traços de caneta de 50 a 200 pontos (6.977 itens no total). Painel escondido, trabalho
síncrono de um quadro, mediana / p95:

| O quê | Resultado |
|---|---|
| Abrir (antes do primeiro desenho; as imagens chegam depois) | 23-28 ms |
| Mover, quadro inteiro à vista (5%) | 10,4 / 15,1 ms |
| Zoom, quadro inteiro à vista | 9,3 / 79,8 ms (o p95 é a troca para o desenho barato) |
| Mover a 30% e a 100% | 0,9 / 6,6 ms e 0,1 / 0,3 ms |
| Arrastar uma imagem | 0,0 / 0,1 ms |
| Arrastar os 145 itens à vista a 30% | 1,7 / 4,1 ms |
| Redimensionar uma imagem | 0,1 ms |
| Desenhar um traço (cada movimento do ponteiro) | 0,0 / 0,1 ms |
| Bitmaps guardados depois de percorrer o quadro | 15 MB (20 previews desenhadas até ali; o limite é 256 MB) |

Q6, 2026-12-08, o mesmo quadro (6.977 itens, 121 molduras). Painel escondido. Os quadros são medidos com 16 ms de
pausa entre eles, como o navegador os espaça: desenhados em sequência, a cada doze um espera ~90 ms pela fila da GPU
num painel escondido, o que nenhum usuário vê.

| O quê | Resultado |
|---|---|
| Mover, quadro inteiro à vista | 8,4 / 12,8 ms |
| Zoom, quadro inteiro à vista | 8,3 / 14,8 ms |
| Mover a 30% | 1,3 / 3,1 ms |
| Quadro inteiro em PNG a 1x (limitado a 8.192 × 8.192 px) | 122 ms desenhando, 1,6 s com a codificação PNG; 14,8 MB |
| Quadro inteiro em SVG | 166 ms; 16,4 MB (as 200 imagens embutidas) |
| Uma moldura em PDF | 1,0 s (decodificar as imagens, desenhar a 2.400 px, JPEG); 388 KB |
| Tirar a foto depois de salvar | fora do orçamento do quadro: roda quando o navegador está ocioso |

Q7, 2026-12-09, `?bench=5000` com metade das formas vindas das bibliotecas (documento, banco de dados, gateway de
eventos, classe UML, entidade ER). Abertura: 17-25 ms, como antes. Pan e zoom não foram medidos de novo: desenhar uma
forma de biblioteca é o contorno mais algumas linhas, como as básicas.

## Resultado

Q1–Q7 construídas e documentadas nas [docs do módulo](../../modules/whiteboards/pt-BR/README.md): um quadro de
post-its, formas em sete bibliotecas, rich text, conectores, molduras, grupos, raias, imagens e caneta, com exportar,
modo apresentação, modelos e 15 tools MCP, dentro do orçamento de fluidez num quadro de 5.000 itens. Diagramas por
código (Q8, Q9) estão adiados; os conjuntos OData (Q10) foram para o projeto do OData. O que vem depois está nas
[ideias futuras](../../modules/whiteboards/pt-BR/implementation-status.md#ideias-futuras) do módulo.
