# Quadros: diagramas a partir de código e arquivos (W6)

[English](README.md)

**Status:** concluído (2026-12-11) na `feat/whiteboards-rebuild`.

Onda W6 do [plano de paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): código Mermaid e
arquivos do draw.io viram itens do quadro.

## Decisões (2026-12-11)

| # | Decisão |
|---|---|
| D1 | A importação roda **no backend**: parsers próprios em C#, posições pelo **MSAGL** (Microsoft Automatic Graph Layout, MIT). O web e o MCP chamam o mesmo código. |
| D2 | Mermaid: diagramas de **fluxograma, sequência, classe e ER**. |
| D3 | **Importação única**: o código vira itens comuns, editados à mão depois; importar de novo cria outra cópia. |
| D4 | Sem caixa "descreva e eu desenho": texto livre para diagrama fica com os agentes via MCP. |
| D5 | draw.io: arquivos `.drawio`/`.xml` (páginas comprimidas também); cada página entra como uma moldura com o nome dela, lado a lado. |

## O que entra

| Origem | Vira |
|---|---|
| Mermaid `flowchart`/`graph` (TD, TB, BT, LR, RL) | Formas dos pacotes `flowchart` e `basic` pelo formato do nó (`[]` processo, `()` arredondado, `([])` terminador, `[[]]` predefinido, `[()]` banco, `(())` círculo, `{}` decisão, `{{}}` preparação, `[/ /]` dados, `[\ \]`, `[/ \]` e `[\ /]` trapézios, `>]` bandeira), conectores pelo tipo de ligação (`-->`, `---`, `-.->`, `==>`, `--o`, `--x`, `<-->`, rótulos `|texto|` ou `-- texto -->`, encadeamentos e `&`), `subgraph` como molduras, preenchimento, borda e cor do texto de `style`/`classDef`/`:::`, comentários `%%`. |
| Mermaid `sequenceDiagram` | Um item `sequence`: `participant`/`actor` (com apelido `as`), mensagens (`->>`, `-->>`, `->`, `-->`, `-x`, `-)`), `Note over/left of/right of`, `alt`/`else`, `opt`, `loop`, `par`/`and`. |
| Mermaid `classDiagram` | Formas `uml.class` (seções de atributos e métodos; `<<interface>>` e `<<enumeration>>` escolhem `uml.interface` e `uml.enum`), conectores de herança, realização, composição, agregação, associação e dependência com as setas e rótulos. |
| Mermaid `erDiagram` | Itens `dbtable` (colunas com tipo, `PK`, `FK`, `UK`, comentário) e conectores pé-de-galinha pelas cardinalidades, com o rótulo da relação. |
| draw.io | Vértices como formas (retângulo, arredondado, elipse, losango, cilindro, hexágono, triângulo, paralelogramo, nuvem e os estilos de fluxograma; o resto vira retângulo), células só de texto como texto, raias e contêineres como molduras, arestas como conectores (pontos de passagem, rótulos, setas, tracejado), cores de preenchimento/borda/fonte como `#rrggbb`. Os rótulos perdem a formatação HTML. Imagens e stencils próprios são pulados e contados. |

O que não for entendido é pulado e vira aviso (com a linha, no Mermaid); uma importação sem nada aproveitável falha
com o primeiro problema.

## API

- `POST /api/v1.0/whiteboards/import` `{ "format": "mermaid" | "drawio", "source": "…" }` → `{ items, warnings }`:
  itens no formato do documento, a partir de (0, 0), com ids próprios. Não muda nenhum quadro. Origem até 500 KB;
  até 500 nós.
- MCP `whiteboards_import_diagram(boardId, format, source, x?, y?)`: o mesmo, acrescentado ao quadro em `x`, `y`
  (padrão: à direita do que já existe), como uma mudança desfazível igual a `whiteboards_add_items`.
- Web: "Importar diagrama" no menu do quadro abre um diálogo (colar Mermaid ou escolher um arquivo do draw.io); os
  itens entram no meio da visão, selecionados, como um passo de desfazer.

## Etapas

| # | Etapa |
|---|---|
| I1 | Contrato; MSAGL adicionado; um serviço de layout (em camadas, uma direção, tamanhos dos nós entrando, posições e rotas das arestas saindo). |
| I2 | Fluxograma Mermaid. |
| I3 | Sequência Mermaid. |
| I4 | Classe Mermaid. |
| I5 | ER Mermaid. |
| I6 | draw.io. |
| I7 | O endpoint e a tool do MCP. |
| I8 | O diálogo no web. |
| I9 | Testes, docs, conferência no navegador. |

## Resultado

Todos os passos construídos. O backend fica em `Application/Importing/` (`MermaidImport` lê o cabeçalho e separa as
instruções; `MermaidFlowchart`, `MermaidSequence`, `MermaidClass`, `MermaidEr`, `DrawioImport`; `GraphLayout` sobre o
MSAGL 1.1.6; `DiagramBuilder`; `DiagramImport` valida o resultado como documento de quadro). Os arquivos draw.io são
lidos com DTD desligado. O diálogo do web insere por `Engine.insert`, o caminho do colar centralizado na vista.

- **Conferido:** 18 testes unitários (layout e um por formato, fontes inválidas, avisos), um teste de integração da tool
  MCP e do endpoint, e no navegador um fluxograma com subgraph e um diagrama ER importados pelo diálogo, o aviso exibido
  e o botão desfazer tirando a importação inteira.
- **Não conferido no navegador:** diagramas de sequência e de classe e um arquivo draw.io (só pelos testes unitários).
- **Sabido:** os avisos saem em inglês; Ctrl+Z logo depois de fechar o diálogo precisa de um clique no quadro antes.
