# Módulo Quadros (Whiteboards)

> Um quadro branco próprio: um quadro infinito de formas e post-its, editado no navegador e por agentes via MCP,
> dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: Q1 a Q3 construídas** (quadros, base do motor, formas básicas e post-its, seleção, desfazer, salvar
> sozinho, tools MCP; rich text; conectores). A documentação completa vem na etapa Q11; até lá, o [projeto](../../../projects/2026-12-06-whiteboards/README.pt-BR.md)
> e o [contrato da Q1](../../../projects/2026-12-06-whiteboards/contracts/q1-contract.md) o descrevem.

## Fatos rápidos

- **Backend:** `Pottmayer.Pandora.Modules.Whiteboards.*`, schema `whiteboards`, tabelas `wbd001_board` (nome,
  contagem de itens, arquivamento) e `wbd002_board_content` (o documento JSON e sua versão). Não depende de outro módulo.
- **Documento:** `{ "version": 1, "items": [...] }`; todo item tem `id`, `type`, `x`, `y`, `w`, `h`, `rotation`, `z`
  e os campos do seu tipo. Tipos e campos desconhecidos são mantidos como estão.
- **Texto:** `text` é um subconjunto do formato de blocos do Notes: `paragraph`, `bulleted`, `numbered` (listas
  aninham em `children`, 3 níveis) e as marcas negrito, itálico, sublinhado, tachado, código, link, cor, marca-texto;
  no máximo 20.000 caracteres. Uma string simples é lida como texto puro. `align` (left, center, right) é um campo de
  estilo. A web edita com um editor TipTap próprio (`components/text/`); o canvas desenha (`engine/textLayout.ts`).
- **Conectores:** `type: "connector"` não tem `x`, `y`, `w`, `h` nem `rotation`: as pontas o posicionam. Uma ponta é
  `{ item, anchor }` (anchor `auto`, `top`, `right`, `bottom`, `left`) ou um ponto livre `{ x, y }`; nunca se prende a
  outro conector. `routing` (`straight`, `curved`, `elbow`) e `label` (rich text) ficam no topo do item; `style` tem
  `stroke`, `strokeWidth` (s, m, l), `dash` (solid, dashed, dotted), `startArrow` e `endArrow` (none, arrow, triangle,
  circle, diamond). Excluir um item exclui os conectores dele no mesmo passo, na web (um desfazer) e pelo MCP.
  `_add_items` aceita uma `key` por item, então uma chamada só adiciona duas formas e o conector entre elas.
- **Salvar:** a web envia o documento inteiro com a versão que leu (`PUT …/content`); versão velha responde 409
  `Whiteboards.VersionConflict`. O MCP edita item a item (adicionar, alterar, excluir) e tenta de novo uma vez num conflito.
- **REST:** `/api/v1.0/whiteboards/boards` (listar, criar, abrir, renomear, arquivar, desarquivar, excluir, salvar conteúdo).
- **MCP:** `whiteboards_list_boards`, `_get_board`, `_create_board`, `_rename_board`, `_archive_board`,
  `_unarchive_board`, `_delete_board`, `_add_items`, `_update_items`, `_delete_items`; tópico do guia `whiteboards`.
- **Frontend:** `client-web/src/modules/whiteboards`. O motor (`engine/`) é TypeScript puro sobre Canvas 2D e não
  importa nada do app (uma regra do ESLint garante); fala com a página pelo `EngineHost`. Tipos de item e formas são
  registrados (`registerItemType`, `registerShape`), então um novo é uma definição.
- **Permissões:** `whiteboards.boards.*`, sob a feature flag `whiteboards`.
