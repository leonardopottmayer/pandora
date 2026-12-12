# Quadros: registros com visões (W4)

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11).

A quarta onda da [paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): um conjunto de
registros com campos tipados que o quadro mostra como tabela, kanban, linha do tempo (Gantt) ou matriz 2×2.
Planejamento no quadro, sem sair dele.

## Decisões (2026-12-11)

| # | Pergunta | Decisão |
|---|---|---|
| D1 | Como dados e visões ficam no quadro? | Um item `records` guarda os campos, os registros e a `view` atual; a barra de estilo troca a visão sem perder dados, como o tipo de um gráfico. Uma visão por vez. |
| D2 | Quais tipos de campo? | Texto, número, seleção (opções com cores), etiquetas (várias opções), data, caixa de seleção. Sem tipo pessoa: o Pandora tem um usuário; uma seleção resolve. |
| D3 | Até onde vai a linha do tempo? | Barras por data de início e fim, marco quando só há início, eixo de dias/semanas/meses, linhas agrupadas por uma seleção (opcional). Sem dependências. |
| D4 | Onde se edita? | Um painel lateral edita campos, registros e ajustes da visão, e preenche registros com linhas coladas de uma planilha. No quadro, no item selecionado, os cartões mudam de coluna no kanban, as barras andam e esticam na linha do tempo e os pontos andam na matriz. |

## Formato do item

O formato (JSON) e as regras estão na [versão em inglês](README.md#item-format). Em resumo:

- `view`: `table`, `kanban`, `timeline` ou `matrix`.
- `fields`: 1 a 20; o primeiro é `text` e é o nome do registro (aparece nos cartões, barras e pontos).
- `options` (só `select` e `tags`): 1 a 30, cada uma `{ id, name, color? }`.
- `records`: até 500, cada um `{ id, values }`, com `values` por id de campo (texto até 1.000 caracteres, número,
  id da opção, lista de ids de etiqueta, data `AAAA-MM-DD`, `true`/`false`).
- Ajustes opcionais por visão (`kanban.group`; `timeline.start`, `end`, `group`, `scale`; `matrix.x`, `y`, `max`,
  `labels`); sem eles, a visão usa o primeiro campo do tipo que precisa.

## Etapas

| Etapa | O quê |
|---|---|
| R1 | Backend: o tipo `records` e suas checagens; testes; guia do MCP. |
| R2 | Quadro: as quatro visões desenhadas, a altura seguindo o conteúdo (a matriz mantém a caixa), a ferramenta na barra, o título editado no lugar, a troca de visão na barra de estilo. |
| R3 | Arrastar no item selecionado: cartões entre colunas do kanban, barras e suas pontas na linha do tempo, pontos na matriz. |
| R4 | Painel: campos (nome, tipo, opções), registros, ajustes da visão, colar de planilha. |
| R5 | Templates (kanban de tarefas e roadmap em linha do tempo no `agile`, matriz de prioridade no `strategy`), os docs estáveis e a checagem no navegador. |

## Resultado

- Backend: o tipo de item `records` com suas validações; `agile` e `strategy` revisados com os templates de quadro de
  tarefas, roadmap em linha do tempo e matriz de prioridades. 22 pacotes do sistema, 93 templates do sistema.
- Web: `engine/items/records.ts` (as quatro visões, seus arrastes, as funções de edição e de colar), `RecordsPanel.tsx`,
  a ferramenta na barra e a troca de visão na barra de estilo. O gancho de arraste dentro do item agora recebe onde o
  arraste começou e pode valer só no item selecionado.
- Testes: 16 casos no backend; um teste web para os arrastes de cartão, barra e ponto, o colar e a troca de tipo.
- Conferido no navegador: o item criado pela barra e salvo; as quatro visões; um cartão arrastado para outra coluna,
  uma barra movida; o painel lateral e um colar que criou um campo de data e uma opção de seleção; os três templates;
  exportação SVG de todas as visões. Não conferido: o tema claro, e um colar real de um app de planilha (o evento de
  colar foi simulado).
