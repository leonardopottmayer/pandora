# Quadros: organização

[English](README.md)

**Status:** concluído (2026-12-12) na `feat/whiteboards-rebuild`.

Quatro melhorias pequenas pedidas depois das ondas de paridade com o Miro: pastas para os quadros, o diálogo de novo
quadro mais rápido, categorias na galeria e uma barra de ferramentas menor.

## Decisões (2026-12-12)

| # | Decisão |
|---|---|
| D1 | **Pastas com subpastas.** Um quadro fica em no máximo uma pasta (nenhuma = a raiz). Excluir uma pasta move o que ela tem (quadros e subpastas) para a pasta de cima. A busca procura em todas as pastas. |
| D2 | **Miniaturas sob demanda.** O diálogo abre na hora; uma miniatura é desenhada quando o cartão aparece, uma por quadro de animação, e guardada em memória pelo documento do modelo e tema. |
| D3 | **Cada modelo diz sua categoria** no arquivo do pacote (`category`), para um pacote (Basic) se espalhar por várias. |
| D4 | **Barra: 8 botões fixos e 5 grupos** (13 ao todo, eram 23). O botão do grupo abre a lista, como o "mais formas", e mostra o ícone do último item usado. |

## Categorias da galeria

O diálogo ganha uma coluna à esquerda: Em branco, Seus modelos e as categorias. A busca cobre todas.

| Chave | Categoria | Modelos de |
|---|---|---|
| `flows` | Fluxos e processos | Flowchart, BPMN, Value stream, Data flow |
| `software` | Software e dados | UML, Entity relationship, Wireframe, Basic (arquitetura de software, diagrama de rede) |
| `cloud` | Nuvem | AWS, Azure, Google Cloud, Kubernetes |
| `agile` | Ágil e projetos | Agile, Basic (Gantt, estrutura analítica) |
| `workshops` | Reuniões e workshops | Reuniões e retrospectivas, Ideação |
| `research` | Pesquisa e design | Pesquisa e design, Mapa mental |
| `strategy` | Estratégia e negócios | Estratégia, Organograma, Basic (T-chart, modelo lógico, Venn, espinha de peixe, gráficos) |
| `presentations` | Apresentações | Apresentações |

## Barra de ferramentas

| Botão | Contém |
|---|---|
| Fixos | Selecionar, Post-it, Texto, Forma, Mais formas, Caneta, Conector, Moldura |
| Diagramas | Tabela de banco, Sequência, Raia, Código |
| Dados e planejamento | Registros, Gráfico, Grade, Cartão |
| Mapas | Mapa de jornada, Mapa de histórias |
| Documentos e slides | Documento, Slide |
| Mídia | Ícones, Imagens, Adesivos |

## Pastas

- Tabela `wbd011_folder` (`id`, `user_id`, `parent_id` nulo na raiz, `name` até 100, `created_at`); uma pasta não pode
  ficar dentro de si mesma nem das suas subpastas. `wbd001_board.folder_id` (nulo = raiz). Excluir move o conteúdo para a pasta de cima antes; as
  chaves estrangeiras só põem nulo como proteção.
- REST em `/api/v1.0/whiteboards/folders`: listar (todas do usuário, planas; o web monta a árvore), criar, renomear,
  mover (`PUT /folders/{id}/parent` `{ parentId }`), excluir. `PUT /boards/{id}/folder` `{ folderId }` move um quadro. `GET /boards` devolve `folderId`.
- MCP: `whiteboards_list_folders`, `_create_folder`, `_rename_folder`, `_move_folder`, `_delete_folder`,
  `_move_board`; `whiteboards_create_board` aceita `folderId`.
- Web: o caminho da pasta atual no topo, depois as pastas e quadros dela na mesma lista, pastas primeiro; quadros e
  pastas arrastados para a linha de uma pasta ou um trecho do caminho, ou movidos com "Mover para…" no menu da linha;
  um quadro novo entra na pasta aberta. O celular usa a mesma lista.
- Primeira versão (trocada no mesmo dia): uma árvore de pastas numa coluna à esquerda, seletor no celular. O user
  achou feia e ruim de usar; as pastas foram para dentro da lista, como num gerenciador de arquivos (opção A de três).

## Passos

| # | Passo |
|---|---|
| O1 | Miniaturas sob demanda e guardadas. |
| O2 | Categorias nos arquivos de pacote e a coluna da galeria. |
| O3 | Os grupos da barra. |
| O4 | Pastas: tabelas, API, MCP. |
| O5 | Pastas na tela da lista. |
| O6 | Testes, docs, conferência no navegador. |

## Resultado

- **O1:** o diálogo abre em 74 ms (maior tarefa 69 ms), antes 1,54 s; só as miniaturas visíveis são desenhadas.
- **O2:** `wbd009_pack_item.category` (migration `20261218120011`), preenchida nos 20 arquivos de pacote (revisões
  subiram); a coluna da galeria mostra Seus modelos e as oito categorias com as contagens.
- **O3:** `BoardToolbar` com os grupos acima; o grupo de mídia abre Ícones (com a aba de adesivos) ou uma imagem.
- **O4–O5:** migrations `20261218120012` (`wbd011_folder`) e `20261218120013` (`wbd001.folder_id`); o agregado
  `Folder` recusa ciclo; cinco endpoints de pasta e o mover quadro; seis tools MCP. Na lista o caminho fica em
  `?folder=`, pastas são linhas da lista e se movem como quadros, e um resultado de busca mostra o caminho da pasta.
- **Conferência:** 223 testes de unidade e 27 de integração (Whiteboards e MCP), 235 testes web, tsc e eslint limpos;
  conferido no navegador: criar pasta, quadro novo dentro dela, Mover para… de quadro e de pasta (a própria pasta
  fica fora do seletor), soltar na linha de uma pasta e no caminho, busca em todas as pastas, excluir pasta, layout de
  celular. Arrastar com o mouse de verdade não foi conferido (o navegador de teste não
  inicia o drag HTML com mouse sintético; o soltar foi conferido com eventos de drag disparados).
