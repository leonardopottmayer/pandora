[← Quadros](README.md) · [English](../en/architecture.md)

# Arquitetura

O módulo pode virar um produto à parte, então as duas metades se sustentam sozinhas: o módulo do backend não depende
de nenhum outro módulo, e o motor da web não importa nada do app.

## Backend

`backend/src/Modules/Whiteboards/`, `Pottmayer.Pandora.Modules.Whiteboards.<Camada>`:

| Projeto | O quê |
|---|---|
| Abstractions | Nome do módulo, schema, feature flag e permissões. |
| Domain | `Aggregates/` (`Board`, `BoardContent`, `BoardImage`); `Documents/`, funções estáticas sobre o documento como `JsonObject` (`BoardDocument` lê e confere, `BoardItems` inclui, altera e exclui itens, `BoardText` confere o rich text, `BoardConnectors`, `BoardContainers`, `BoardMedia`, `BoardAlign`); `Shapes/` (`ShapeCatalog` sobre o `shapes.json` embutido). |
| Application | Comandos e consultas; `Services/BuiltInTemplates` sobre os `Templates/*.json` embutidos. |
| Persistence | Mapeamentos EF Core e repositórios; os bytes das imagens pelo `IFileStorage` do próprio módulo (`DatabaseFileStorage` na `wbd004_file_blob`). |
| Presentation | `WhiteboardsController`, `BoardImagesController`, `BoardTemplatesController`; tools MCP em `Mcp/` (`BoardTools`, `BoardItemTools`) e o tópico `whiteboards` do guia. |

- **O documento é JSON de ponta a ponta.** O backend nunca mapeia itens para classes: percorre uma árvore `JsonNode`,
  confere o que conhece e deixa tipos e campos desconhecidos como estão. Uma gravação guarda o documento e sobe a
  versão numa unidade de trabalho; `wbd001.item_count` e `updated_at` acompanham, então a lista nunca lê documentos.
- **O MCP edita itens, a web salva documentos.** `_add_items`, `_update_items` e `_delete_items` leem o documento,
  mudam só os campos citados, conferem e salvam com a versão lida; num conflito tentam de novo uma vez com uma leitura
  nova.
- **Imagens** são conferidas e medidas pelo processador ImageSharp compartilhado (`Shared.Infrastructure/Images`);
  acima de 1024 px é feita uma prévia WebP.
- **Testes:** `backend/tests/Pottmayer.Pandora.Modules.Whiteboards.Tests` (documentos, contêineres, imagens e
  caneta, bibliotecas de formas) e `IntegrationTests/Modules/Whiteboards` (REST e MCP).

## Motor (web)

`client-web/src/modules/whiteboards/engine/`, TypeScript puro sobre Canvas 2D. Uma regra do ESLint proíbe que ele
importe o app, React ou antd: ele fala com a página só pelo `EngineHost` (`host.ts`): cores e fonte do tema, avisos de
mudança, abrir os editores de texto e de título, links, carregar e enviar imagens. A página (`pages/BoardPage.tsx`) é
o host; `components/` tem as partes React em volta do canvas (barra, painel de estilo, painel de molduras, diálogo de
exportar, o editor TipTap).

| Arquivo | O quê |
|---|---|
| `Engine.ts` | Entrada (ponteiro, teclado, roda), ferramentas, seleção, as operações de edição; dono do resto. |
| `model.ts` | Os tipos do documento e dos itens. |
| `store.ts` | `ItemStore`: os itens, a ordem (`layer`, depois `z`), os pais, as caixas calculadas dos conectores. |
| `commands.ts` | `AddItems`, `RemoveItems`, `PatchItems`, `Batch` e `History`: o desfazer guarda inversos pequenos, nunca uma cópia do quadro. |
| `spatial.ts` | `GridIndex`: o que está à vista e o que está sob o ponteiro. |
| `renderer.ts` | Dois canvas: a cena e, por cima, a camada de interação (seleção, alças, guias, o que está sendo arrastado). Arrastar redesenha só a de cima. Abaixo de `LOD_ZOOM` (0,3) os itens desenham barato (texto como barras). |
| `textLayout.ts` | Layout do rich text, em cache por item até mudar texto, largura ou estilo. |
| `registry.ts` | Tipos de item e formas (abaixo). |
| `builtins.ts` | Registra o que vem com o motor, do mesmo jeito que um plugin faria. |
| `items/` | Uma pasta por tipo: `sticky`, `shape`, `connector` (com `routing.ts`), `frame`, `group`, `swimlane`, `image`, `pen`, `icon`, `unknown`. |
| `icons.ts` | Os conjuntos de ícones (`../icons/*.json`, gerados por `scripts/build-board-icons.mjs`): carga sob demanda, consulta, busca, cores de marca. |
| `shapes/` | Um arquivo por biblioteca, mais `common.ts` (contornos, margens, compartimentos). |
| `tools/`, `clipboard.ts`, `images.ts`, `minimap.ts`, `present.ts`, `export/` | Organizar e transformar, a área de transferência, o cache de imagens, o minimapa, o modo apresentação, PNG / SVG (`svgContext.ts`) / PDF (`pdf.ts`). |

Só se desenha em `requestAnimationFrame` e só quando algo mudou. O orçamento é 60 fps para arrastar a vista, zoom,
arrastar e redimensionar num quadro de 5.000 itens e abrir em menos de um segundo; as medições de cada etapa estão no
[projeto](../../../projects/2026-12-06-whiteboards/README.pt-BR.md). `?bench=5000` numa página de quadro gera o quadro
de teste.

## Como estender

Nada no núcleo cita um tipo ou uma forma: cada um é uma definição registrada num lugar só.

### Um tipo de item novo

1. **Web:** uma pasta em `engine/items/` com um `ItemTypeDefinition` (`registry.ts`): `type`, `defaultSize`,
   `create`, `draw`, `hitTest`, `textBox`, `styles` e as partes opcionais de que precisar (`connectable`, `sections`,
   `place`/`attachedTo` para um item posicionado por outros, `ends`, `layer`, comportamento de contêiner). Registre em
   `builtins.ts`. Uma ferramenta para ele entra em `ToolName` (`host.ts`), na barra e, se tiver tecla, em
   `shortcuts.ts`.
2. **Backend:** o documento já o guarda. Para conferir os campos e deixar o MCP criá-lo, inclua as regras em
   `Domain/Documents` (como `BoardMedia` faz para imagens e caneta) e os campos em `BoardItemChange` / `NewBoardItem`.
3. **Guia MCP:** descreva-o no tópico `whiteboards`.

### Uma biblioteca de formas nova

1. **Web:** `engine/shapes/<biblioteca>.ts` com os `ShapeDefinition` (`name` = `biblioteca.forma`, contorno,
   `textBox`, `sections` e `decorate` opcionais), registrada em `builtins.ts`; nomes e rótulos nos arquivos de i18n.
2. **Backend:** inclua as formas em `Domain/Shapes/shapes.json` (tamanho, seções, cores). O teste do motor
   `shapes.test.ts` falha quando as duas listas diferem.
3. **Modelo:** um `Templates/<nome>.json` no projeto Application (nome e itens por idioma, itens com `key` para os
   conectores os citarem); vai como recurso embutido.
4. Pontas de conector novas, se a notação pedir: uma ponta em `items/connector/` e o nome dela em `BoardConnectors`.

### Um tipo de diagrama novo

Hoje um tipo de diagrama é uma biblioteca de formas mais o seu modelo (UML, ER, BPMN…). Diagramas por código (sintaxe
do Mermaid) estão adiados; veja o [projeto](../../../projects/2026-12-06-whiteboards/README.pt-BR.md).
