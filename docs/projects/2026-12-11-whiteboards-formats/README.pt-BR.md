# Quadros: formatos novos (W5)

[English](README.md)

**Status:** concluído (2026-12-11) na `feat/whiteboards-rebuild`.

Onda W5 do [plano de paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): camadas, adesivos,
documento no quadro, slides, mapa de jornada e mapa de histórias.

## Decisões (2026-12-11)

| # | Pergunta | Decisão |
|---|---|---|
| D1 | Documento no quadro | Um item `doc` com cara de página e o texto rico do quadro, que ganha títulos, tarefas, citações e divisores (os nomes de bloco do Notes). Nem o editor do Notes, nem link para página do Notes. |
| D2 | Mapa de jornada e de histórias | Dois itens com layout automático (`journey`, `storymap`), com painel lateral e arrastes, como o diagrama de sequência; os templates da W2 passam a usar eles. |
| D3 | Adesivos | Twemoji (gráficos CC BY 4.0, `jdecked/twemoji` v17.0.3), limpos num JSON lazy servido pelo próprio front, desenhados como itens `icon` com nome `emoji.<código>`; nomes e categorias dos dados do `emoji-picker-react` (já instalado). Nada é buscado em tempo de execução. |
| D4 | Slides | Um item `slide` próprio (16:9, guarda itens como a moldura) com notas e fundo; a apresentação percorre os slides quando o quadro tem algum, senão as molduras. |
| D5 | Camadas | Camadas nomeadas em `board.layers`; o item cita sua `layer`. Itens de camada oculta não são desenhados, clicáveis nem exportados; os de camada travada não podem ser selecionados. Sem camada = camada base, sempre visível. |

## Formato

**Quadro e itens**

```json
{ "board": { "layers": [{ "id": "l1", "name": "Notas", "hidden": true, "locked": false }] },
  "items": [{ "id": "a", "type": "sticky", "layer": "l1", "...": "..." }] }
```

Até 20 camadas, ids únicos (`^[A-Za-z0-9_-]{1,40}$`), nomes de 1–100 caracteres; a `layer` de um item cita uma delas.

**Texto rico** ganha os blocos `heading` (`props.level` 1–3), `todo` (`props.checked`), `quote` e `divider` (sem
conteúdo). Só o editor do `doc` oferece; todo item de texto desenha.

**Itens**

| Tipo | Caixa | Guarda itens | `data` |
|---|---|---|---|
| `doc` | sim, nunca girado, altura segue o texto | não | `text`, `style` (`fontSize`, `font`, `fill`) |
| `slide` | sim, nunca girado, 16:9 | sim | `title`, `notes` (≤ 5.000 caracteres), `order`, `style` (`fill`) |
| `journey` | sim, nunca girado, altura segue as raias | não | `title`, `stages` (`id`, `name`), `lanes` (`id`, `name`, `kind`: `text` ou `emotion`, `color`), `cells` (id da raia → id da etapa → texto), `scores` (id da etapa → −2…2), `style` |
| `storymap` | sim, nunca girado, tamanho segue as histórias | não | `title`, `activities` (`id`, `name`, `color`), `steps` (`id`, `activity`, `name`), `releases` (`id`, `name`), `stories` (`id`, `step`, `release`, `text`), `style` |

Limites: jornada com 1–20 etapas e 1–12 raias, texto da célula ≤ 500; mapa de histórias com 1–30 atividades, 1–100
passos, 1–10 releases, ≤ 500 histórias, textos ≤ 300.

## Etapas

| # | Etapa |
|---|---|
| F1 | Camadas: validação no backend, engine (desenho, clique, seleção, exportação sem as ocultas), painel de camadas (criar, renomear, ocultar, travar, remover, mover a seleção para uma camada; o empilhamento segue pelo `z`). |
| F2 | Adesivos: baixar e limpar o Twemoji, o conjunto `emoji`, aba Adesivos no painel de ícones com categorias e busca, exportação SVG, `LICENSES.md`. |
| F3 | Documento: blocos novos do texto rico (backend, canvas, editor), o item `doc` e sua ferramenta, tarefa marcada com um clique no quadro. |
| F4 | Slides: o item `slide` e sua ferramenta, painel de slides (ordem, título, notas), apresentação pelos slides com as notas, pacote `presentations` com layouts de slide. |
| F5 | Mapa de jornada: o item, o painel, arrastar os pontos de emoção; o template de pesquisa passa a usar ele. |
| F6 | Mapa de histórias: o item, o painel, arrastar histórias entre células; o template ágil passa a usar ele. |
| F7 | Testes, docs, checagem no navegador. |

## Resultado

- Backend: `board.layers` e `layer` no item; blocos de texto rico `todo`, `heading`, `quote`, `divider`; os tipos
  `doc`, `slide`, `journey` e `storymap` com suas validações; uma raia pode ficar num slide e a foto pode ser cortada
  num slide. Um pacote novo `presentations` (5 apresentações); `research.customer-journey` e `agile.user-story-map`
  refeitos nos itens novos. 23 pacotes do sistema, 98 templates do sistema.
- Web: o painel de camadas; 1.892 adesivos Twemoji (`icons/emoji.json`, aba Adesivos com categorias e busca); o item
  `doc` com o editor de blocos e tarefas marcadas no quadro; o item `slide`, o painel de slides (ordem, títulos,
  notas) e as notas do apresentador na apresentação (N); os itens `journey` e `storymap` com painéis, arraste dos
  pontos de emoção e das histórias. O gancho de arraste dentro do item agora recebe a medida do texto, e um gancho
  `click` age num clique no item.
- Testes: 202 testes unitários no backend (camadas, blocos, doc, slide, mapa de jornada e de histórias), 14 de
  integração; 235 testes web (camadas, doc, ida e volta do texto rico, arrastes e edições dos dois mapas).
- Conferido no navegador: os três templates novos renderizam (raias e curva da jornada, cartões e faixas do mapa de
  histórias, um pitch deck); a apresentação percorre os slides e N mostra as notas; o painel de slides reordena e
  salva; exportação SVG do mapa de jornada; o painel de camadas e a aba Adesivos abrem; um `doc` criado e salvo. Não
  conferido: o tema claro, clicar na tarefa de um doc no navegador (coberto por teste), arrastar pontos de emoção e
  histórias no navegador (testes unitários), os painéis da jornada e do mapa de histórias no navegador.
