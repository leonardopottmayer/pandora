# Quadros 2

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** planejado. Início em 2026-12-09.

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

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| W1 | Acabamento do dia a dia: criação rápida pelos lados do item (um clique cria uma cópia ligada), texto do post-it que encolhe para caber, copiar e colar estilo, medidas ao redimensionar, saltos de linha onde conectores se cruzam, dobrar conector à mão (`points`) | planejada |
| W2 | Mapa mental de verdade: `Tab` cria filho, `Enter` cria irmão, layout automático (direita, dois lados, árvore para baixo), ramos que recolhem com contador e mantêm a cor; o mesmo layout de árvore para organograma e WBS; "adicionar filho" no MCP | planejada |
| W3 | Ícones para system design: logos de tecnologia e ícones gerais de conjuntos com licença aberta, os ícones oficiais de arquitetura de AWS, Azure e Google Cloud nos termos deles; modelos para os tipos de diagrama que faltam (Venn, espinha de peixe, T-chart, árvore de decisão, mapa conceitual, fluxo de dados, arquitetura de nuvem) | planejada |
| W4 | Quadros grandes: camadas (esconder, travar), link para um item e entre itens, vista inicial e fundo do quadro, histórico de versões (como as páginas do Notes) | planejada |
| W5 | Itens estruturados: bloco de código com realce, grade, carta virável, um item de documento reaproveitando os blocos do Notes | planejada |
| W6 | Docs estáveis | planejada |

## Resultado

Preenchido ao terminar.
