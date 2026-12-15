[← Quadros](README.md) · [English](../en/architecture.md)

# Arquitetura

O módulo pode virar um produto à parte, então as duas metades se sustentam sozinhas: o módulo do backend não depende
de nenhum outro módulo, e o motor do web não importa nada do app.

## Backend

`backend/src/Modules/Whiteboards/`, `Pottmayer.Pandora.Modules.Whiteboards.<Camada>`:

| Projeto | O quê |
|---|---|
| Abstractions | Nome do módulo, schema, feature flag e permissões. |
| Domain | `Aggregates/` (`Board`, `BoardContent`, `BoardVersion`, `BoardPicture`, `BoardImage`, `UserTemplate`, `Pack`, `PackItem`, `PackGrant`); `Documents/`, funções estáticas sobre o documento como `JsonObject`: `BoardDocument` lê e valida, `BoardEdits` adiciona, altera e exclui itens, `BoardSettings`, `BoardTrees`, `RichText`, `ItemStyle`, `BoardColors`, e `Types/` com um `IBoardItemType` por tipo de item, listados em `BoardItemTypes.BuiltIn`. |
| Application | Commands e queries; `Services/BoardDocumentEditor` (o ciclo ler, alterar, validar e salvar das tools de itens do MCP); `SystemPacks/` (os arquivos de pacote embutidos e o `SystemPackSync`); `Importing/` (`DiagramImport`: um importador por tipo de diagrama Mermaid e um para o draw.io, `GraphLayout` sobre o layout em camadas do MSAGL, saída validada com `BoardDocument.Parse`). |
| Infrastructure | `SystemPackSyncService`, o job de inicialização que sincroniza os pacotes do sistema. |
| Persistence | Mapeamentos EF Core e repositórios; fotos dos quadros pelo `IFileStorage` do próprio módulo, em `wbd006_file_blob`; as imagens ficam na biblioteca (Files, via `ILibrary`). |
| Presentation | `WhiteboardsController`, `BoardImagesController`, `TemplatesController`, `PacksController`, `ImportController`; tools MCP em `Mcp/` (`BoardTools`, `BoardItemTools`). O tópico do guia fica no Host (`Mcp/Guide/whiteboards.md`). |

- **O documento é JSON de ponta a ponta.** O backend nunca mapeia itens para classes: percorre uma árvore `JsonNode`,
  e cada tipo de item valida o próprio `data` (`Check`) e o que pode contê-lo (`CheckParent`).
- **Um salvamento troca o documento e sobe a versão** num único comando, que antes copia o documento antigo para
  `wbd007` quando cabe uma versão; assim, um salvamento recusado não guarda nada. `wbd001.item_count` e `updated_at`
  acompanham.
- **O MCP edita itens, o web salva documentos.** `whiteboards_add_items`, `_update_items` e `_delete_items` passam pelo
  `BoardDocumentEditor`: lê, altera só os campos citados, valida, salva com a versão lida e, num conflito, tenta mais
  uma vez a partir de uma leitura nova.
- **Imagens e fotos** são validadas e medidas pelo processador ImageSharp compartilhado (`Shared.Infrastructure/Images`),
  que também recorta uma moldura da foto.
- **Testes:** `backend/tests/Pottmayer.Pandora.Modules.Whiteboards.Tests` (documentos, tipos de item, edições, árvores,
  pacotes, quadros e fotos).

## Motor (web)

`client-web/src/modules/whiteboards/engine/`, TypeScript puro sobre dois canvases. Fala com a página só por
`EngineHost` (`host.ts`): cores e fonte do tema, avisos de mudança, os editores de texto e de título, links, e carregar
e enviar imagens. A página (`pages/BoardPage.tsx`) é o host; `components/` tem as partes React em volta do canvas
(barra de ferramentas, barra de estilo, painéis de formas e ícones, histórico e prévia de versão, busca, exportação, o
editor de texto TipTap).

| Arquivo | O quê |
|---|---|
| `Engine.ts` | Entrada (ponteiro, teclado, roda), ferramentas, seleção e as operações de edição; toda mudança passa por um comando e reposiciona as árvores no mesmo passo de desfazer. |
| `model.ts` | O documento e os tipos de item, e o `parseDocument`, que guarda intacto o que não sabe desenhar. |
| `store.ts` | `ItemStore`: os itens, a ordem, os pais, os filhos nas árvores, as caixas calculadas dos conectores. |
| `commands.ts` | `AddItems`, `RemoveItems`, `PatchItems`, `Batch` e `History`: o desfazer guarda inversos pequenos. |
| `spatial.ts` | `GridIndex`: o que está à vista e o que está sob o ponteiro. |
| `renderer.ts` | O canvas da cena e, por cima, a camada de interação (seleção, alças, guias); arrastar redesenha só a de cima. |
| `textLayout.ts`, `text.ts` | Layout do texto rico, em cache por item. |
| `registry.ts` | `ItemTypeDefinition` e o registro de tipos (abaixo). |
| `builtins.ts` | Registra o que vem com o motor. |
| `items/` | Um arquivo por tipo de item (`connector/` é uma pasta, com o roteamento). |
| `tree.ts` | Layout das árvores, linhas dos galhos, o selo do galho recolhido e onde entra um nó novo. |
| `shapes/`, `icons.ts`, `shapeIcon.ts` | Formas e ícones dos pacotes, desenhados a partir dos dados do pacote. |
| `arrange.ts`, `transform.ts`, `clipboard.ts`, `images.ts`, `highlight.ts`, `minimap.ts`, `present.ts`, `picture.ts`, `export/` | Organizar, mover e redimensionar, a área de transferência, o cache de imagens, cores do código (highlight.js), o minimapa, o modo apresentação, o envio da foto, exportação PNG / SVG / PDF. |

`new Engine(container, host, document, { readOnly: true })` é o motor só leitura que a prévia de versão usa.

## Como estender

Nada no núcleo cita um tipo: cada um é uma definição registrada num só lugar.

### Um tipo de item novo

1. **Backend:** um `IBoardItemType` em `Domain/Documents/Types` (`Name`, `HasBox`, `HoldsItems`, `Check`,
   `CheckParent`), incluído em `BoardItemTypes.BuiltIn`, com testes em `DocumentTests`.
2. **Web:** uma `ItemTypeDefinition` em `engine/items/` (`type`, `defaultSize`, `create`, `draw`, `hitTest`,
   `textBox`, `styles`, e os ganchos opcionais de que precisar: `place`/`attachedTo`, `slots`, `titles`, `divider`,
   `commands`, `container`), registrada em `builtins.ts`; uma ferramenta em `ToolName` (`host.ts`) e na barra.
3. **Guia do MCP:** descrever os campos no tópico `whiteboards`.

### Um pacote novo

Um arquivo JSON em `Application/SystemPacks/` (`id` fixo, `key`, `name`, `access`, `revision` e itens do tipo
`shape`, `icon` ou `template`); todo JSON ali vai como recurso embutido. Subir a `revision` faz a próxima
inicialização sincronizá-lo; um pacote que sai do código é aposentado, não excluído, para os quadros continuarem
desenhando.
