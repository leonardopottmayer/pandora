# Quadros (Whiteboards)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** planejado. Início em 2026-12-06.

## Objetivo

Um quadro branco nosso, tão completo quanto os pagos: quadro infinito, formas, post-its, rich text,
conectores, frames, imagens, caneta, exportação, templates; editável pelo MCP e gerado a partir de
código.

## Decisões

- Módulo novo **Whiteboards** ("Quadros"), prefixo `wbd`; não "Boards", que o Projects usa.
- **Do zero em Canvas 2D**, sem biblioteca de quadro; o quadro é um modelo JSON que o canvas só desenha.
- **Rich text desde o início**, reaproveitando os trechos de texto do Notes.
- **Fluido**: 60 fps num quadro de 5.000 itens, abrindo em menos de 1 s; etapa que não bate a meta não está pronta.
- **Código → quadro** com a sintaxe de fluxograma do Mermaid e leitor próprio em C# (sem a biblioteca do
  Mermaid), extras só pelos mecanismos do próprio Mermaid; o MSAGL calcula o layout; roda no backend para
  o MCP usar.
- Fora por enquanto: colaboração em tempo real, comentários, apresentação, votação, desenho pensado para
  toque.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| Q1 | Módulo, lista de quadros, base do motor, formas e post-its, seleção, desfazer, salvar sozinho | planejada |
| Q2 | Rich text | planejada |
| Q3 | Conectores | planejada |
| Q4 | Frames, grupos, alinhamento, copiar/colar | planejada |
| Q5 | Imagens, caneta, minimapa | planejada |
| Q6 | Exportar PNG/SVG/PDF, templates | planejada |
| Q7 | Código → quadro | planejada |
| Q8 | Tools MCP e conjuntos OData | planejada |
| Q9 | Docs estáveis | planejada |

## Resultado

Preenchido ao terminar.
