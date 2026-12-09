# Módulo Quadros (Whiteboards)

> Um quadro branco próprio: um quadro infinito de formas, post-its, conectores, molduras, imagens e diagramas, editado
> no navegador e por agentes via MCP, dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: construído** — Q1–Q7 e estas docs; diagramas por código estão adiados e os conjuntos OData foram para o
> projeto do OData. Veja o [projeto](../../../projects/2026-12-06-whiteboards/README.pt-BR.md) e a
> [spec](../../../projects/2026-12-06-whiteboards/spec.pt-BR.md).

Um quadro é um documento JSON de itens que o canvas só desenha: post-its, formas de sete bibliotecas (básica,
fluxograma, organograma, mapa mental, BPMN, UML, ER), conectores, molduras que também são slides, grupos, raias,
imagens e traços de caneta. A web salva o documento inteiro com a versão; agentes incluem, alteram e excluem itens um
a um.

## Documentação

- [Visão geral](overview.md) — conceitos, regras, cada tipo de item, as telas e os atalhos.
- [Arquitetura](architecture.md) — o backend, o motor em Canvas 2D e como incluir um tipo de item, uma biblioteca de
  formas ou um modelo.
- [Modelo de dados](data-model.md) — schema `whiteboards`, tabelas `wbd001`–`wbd004` e o formato do documento.
- [Referência da API](api-reference.md) — endpoints REST e tools MCP.
- [Status da implementação](implementation-status.md) — o que cada etapa construiu, o que falta e ideias futuras.

## Fatos rápidos

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`. Não depende de nenhum outro módulo.
- **Frontend:** `client-web/src/modules/whiteboards`; o motor (`engine/`) não importa nada do app e fala com ele pelo
  `EngineHost`.
- **Permissões:** `whiteboards.boards.*` e `whiteboards.templates.read` / `.create`, sob a feature flag `whiteboards`;
  o papel de membro recebe `whiteboards.*`.
- **MCP:** 15 tools (`whiteboards_*`) e o tópico `whiteboards` do guia.
