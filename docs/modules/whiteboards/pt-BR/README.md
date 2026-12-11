# Módulo Quadros (Whiteboards)

> Um quadro branco próprio ("Quadros"): um quadro infinito de notas adesivas, formas, conectores, molduras, imagens,
> ícones, código, tabelas, raias e mapas mentais, editado no navegador e por agentes via MCP.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: construído** — reconstruído do zero na `feat/whiteboards-rebuild` (2026-12-11), a partir do aprendido em
> [Whiteboards](../../../projects/2026-12-06-whiteboards/README.md) e no Quadros 2. O que falta está em
> [Status da implementação](implementation-status.md).

Um quadro é um documento JSON de itens. Cada item tem alguns campos comuns (`id`, `type`, `z`, `parent`, `locked`,
`tree`, e uma caixa nos tipos que têm) e os campos do próprio tipo em `data`. O web salva o documento inteiro com a
versão que leu; agentes adicionam, alteram e excluem itens um a um. Formas e ícones vêm de **pacotes** sincronizados a
partir do código na inicialização. O quadro guarda estados anteriores (o histórico) e a última foto que o web tirou.

## Documentação

- [Visão geral](overview.md) — conceitos, regras, cada tipo de item e as telas.
- [Arquitetura](architecture.md) — o backend, o motor em Canvas 2D e como adicionar um tipo de item ou um pacote.
- [Modelo de dados](data-model.md) — schema `whiteboards`, tabelas `wbd001`–`wbd010` e o formato do documento.
- [Referência da API](api-reference.md) — endpoints REST e tools MCP.
- [Status da implementação](implementation-status.md) — o que cada peça construiu e o que falta.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`. Não depende de nenhum outro módulo.
- **Frontend:** `client-web/src/modules/whiteboards`; o motor (`engine/`) não importa nada do app e fala com ele por
  `EngineHost`.
- **Permissões:** `whiteboards.boards.*`, `whiteboards.templates.*` e `whiteboards.packs.read`, sob a feature flag
  `whiteboards`.
- **MCP:** 22 tools (`whiteboards_*`) e o tópico do guia `whiteboards`.
