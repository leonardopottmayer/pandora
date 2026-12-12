# Quadros: gráficos

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11) na `feat/whiteboards-rebuild`.

Gráficos num quadro: colunas, barras, linhas, áreas, pizzas e roscas desenhados a partir de números que o usuário
digita ou cola. Um item `chart` guarda os dados e o quadro desenha, então trocar de barras para linha mantém os
números.

## Decisões (2026-12-11)

| # | Pergunta | Decisão |
|---|---|---|
| D1 | Quais gráficos? | Coluna e barra (agrupadas ou empilhadas), linha e área, pizza e rosca. Dispersão e radar ficam de fora. |
| D2 | Como ficam guardados? | Um item `chart` com o seu `kind`; a barra de estilo troca o tipo sem perder os dados. |
| D3 | Como os dados entram? | Uma grade de categorias × séries no painel lateral; colar de uma planilha (separada por tab) preenche. |
| D4 | Dados de outros módulos? | Não: o gráfico guarda os próprios números. Ligar ao Finanças espera até fazer falta. |

## Formato do item

```json
{ "type": "chart", "data": {
  "kind": "column", "stacked": false, "title": "Revenue by quarter",
  "categories": ["Q1", "Q2", "Q3", "Q4"],
  "series": [{ "id": "a", "name": "2025", "values": [12, 15, 9, 18], "color": "blue" },
             { "id": "b", "name": "2026", "values": [14, 17, null, 21] }],
  "legend": true, "labels": false,
  "style": { "fontSize": "m", "font": "sans" } } }
```

- `kind`: `column` (barras verticais), `bar` (barras horizontais), `line`, `area`, `pie` ou `donut`. `stacked` vale
  para `column`, `bar` e `area`.
- `categories`: 1 a 50 nomes, texto simples de até 100 caracteres.
- `series`: 1 a 10, cada uma `{ id, name, values, color? }`. `values` tem um número (ou `null`, um buraco) por
  categoria. `color` é um nome da paleta ou `#rrggbb`; sem ela a série pega a próxima cor da paleta.
- Pizza e rosca desenham a primeira série, uma fatia por categoria; valores negativos ficam de fora.
- `legend` (padrão true) mostra as séries (ou as fatias); `labels` (padrão false) escreve cada valor.
- `title` é texto simples opcional de até 200 caracteres, editado no quadro.

## Etapas

| Etapa | O quê |
|---|---|
| C1 | Backend: o tipo `chart` e as validações; testes; guia do MCP. |
| C2 | Canvas: o desenho (eixos, grade, legenda), a ferramenta na barra, o título editado no lugar, a troca de tipo na barra de estilo. |
| C3 | Painel: a grade de categorias × séries, cores, empilhado/legenda/rótulos, colar de planilha. |
| C4 | Um template de gráfico no pacote `basic`, os docs estáveis e a conferência no navegador. |

## Resultado

C1–C4 construídos. Números digitados ou colados valem nos dois formatos: "1.234,5" e "1,234.5" são 1234,5, e "1.500"
é 1500. O template é o "Charts" do pacote `basic` (coluna, linha e rosca). Docs alterados:
[visão geral](../../modules/whiteboards/pt-BR/overview.md#tipos-de-item),
[modelo de dados](../../modules/whiteboards/pt-BR/data-model.md),
[status da implementação](../../modules/whiteboards/pt-BR/implementation-status.md).
