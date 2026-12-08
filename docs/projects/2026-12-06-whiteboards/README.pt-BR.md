# Quadros (Whiteboards)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** em andamento. Início em 2026-12-06.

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
| Q1 | Módulo, lista de quadros, base do motor (interface de hospedeiro, registros), formas e post-its, seleção, desfazer, salvar sozinho | planejada |
| Q2 | Rich text | planejada |
| Q3 | Conectores | planejada |
| Q4 | Frames, grupos, alinhamento, copiar/colar | planejada |
| Q5 | Imagens, caneta, minimapa | planejada |
| Q6 | Exportar PNG/SVG/PDF, modo apresentação, templates | planejada |
| Q7 | Bibliotecas de formas | planejada |
| Q8 | Código → quadro: fluxograma | planejada |
| Q9 | Código → quadro: mais tipos de diagrama | planejada |
| Q10 | Conjuntos OData | planejada |
| Q11 | Docs estáveis | planejada |

Toda etapa também entrega as suas tools MCP e começa pelo contrato em [contracts/](contracts/) ([Q1](contracts/q1-contract.md), em inglês).

## Resultado

Preenchido ao terminar.
