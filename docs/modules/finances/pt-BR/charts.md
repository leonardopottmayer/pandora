# Gráficos e Visão geral

[← Voltar ao índice](README.md) · Relacionados: [Lançamentos](transactions.md), [Cartões e faturas](cards-and-statements.md), [Investimentos](investments.md), [Cotações](quotes.md), [Referência de API](api-reference.md)

> **Status:** G1 a G4 construídas (2026-12-02). Decidido com o usuário: `@ant-design/charts`,
> layout fixo com o tipo de gráfico trocável, números vindos de endpoints REST de agregação.

## Objetivo

Ver as finanças em vez de ler listas. Cada pergunta comum ("onde foi o dinheiro este mês?", "estou gastando
mais rápido que no mês passado?", "como está dividida a carteira?") vira um **card**: um título, um gráfico e
um seletor que troca o tipo do gráfico (rosca, barra, linha…). Os cards aparecem em faixas no topo das
páginas do Finances e todos juntos numa tela nova, **Visão geral**.

## Decisões

| # | Decisão | Por quê |
|---|---|---|
| GR-1 | **Biblioteca `@ant-design/charts`**, pelo pacote dos gráficos estatísticos dela (`@ant-design/plots`, sem o de grafos), carregada sob demanda (import dinâmico) só nas telas que têm card. | Mesmo ecossistema do antd v6: o tema, o modo escuro e a cor de destaque vêm dos tokens. O carregamento sob demanda não pesa nas outras telas. |
| GR-2 | **Layout fixo.** Os cards de cada tela e a ordem deles são definidos no código. Cada card só troca o tipo do gráfico, entre os tipos que fazem sentido para o dado dele. | É o que precisamos agora. O dashboard montável fica como ideia futura (abaixo) e reaproveita os mesmos cards. |
| GR-3 | **O tipo escolhido fica salvo por usuário** numa tabela do Finances (`fin027_chart_view`), não no navegador. | O mesmo dashboard no celular e no computador. A preferência de um módulo fica no módulo, como no Agenda. |
| GR-4 | **Números vêm de endpoints REST de agregação** (`/analytics/...`). O banco soma, o front só desenha. | Rápido com anos de lançamentos. Os mesmos serviços servem ao Jarvis e, depois, a um GraphQL do dashboard montável, sem refazer a agregação. |
| GR-5 | **Gasto = `expense` − `refund`**, em contas e faturas, só lançamentos `posted`. Ficam fora: transferências, aportes, resgates, rendimentos, ajustes, saldo inicial, pagamento de fatura e quitação sem caixa. | O pagamento da fatura é dinheiro indo da conta para o cartão: contá-lo somaria a compra duas vezes. Estorno abate o gasto da mesma categoria. |
| GR-6 | **Receita = `income`**, só `posted`. Rendimento de investimento (`yield`) fica nos cards de investimentos, não na receita. | A receita mostra o que entra do trabalho e de outras fontes; misturar rendimento confunde a taxa de poupança. |
| GR-7 | **A compra no cartão conta na data da compra** (`occurred_on`), não no mês da fatura. Só o card de faturas usa o mês de referência da fatura. | "Quanto gastei em março" é o que se comprou em março. |
| GR-8 | **Categoria filha soma na mãe** por padrão. Clicar na mãe abre as filhas. Lançamento sem categoria aparece como "Sem categoria". | As 2 camadas de categoria do sistema ficariam ilegíveis numa rosca só. |
| GR-9 | **Uma moeda por gráfico, sem conversão.** Os endpoints recebem `currency`, com padrão BRL. O seletor de moeda só aparece se o usuário tiver contas ou cartões em mais de uma. | Converter para reais é a parte 3. Somar dólar com real sem câmbio estaria errado. |
| GR-10 | **Cores:** a cor da categoria, da tag, da conta ou do cartão quando existe; senão, a paleta do tema. | O mesmo "Mercado" tem a mesma cor em todos os cards. |
| GR-11 | **Clicar numa fatia ou barra abre a lista filtrada** (Transações por categoria, tag, mês, conta ou cartão). | O gráfico mostra o "quanto"; a lista mostra o "o quê". |
| GR-12 | **Patrimônio e saldos ao longo do tempo usam um ponto por fim de mês**, reaproveitando o cálculo do valor atual (INV-9) com uma data de corte. | Um ponto por dia custaria caro e, sem cotações, os investimentos só mudariam em degraus mesmo. Com a [parte 2](quotes.md) o gráfico melhora sozinho. |
| GR-13 | **Sem dados, o card diz isso** ("Nenhum gasto neste período") em vez de um gráfico vazio. | Um eixo vazio parece erro. |

## Os cards

Os tipos marcados com ⭐ são o padrão. O seletor só oferece os tipos listados.

### Gastos e receitas

| # | Card | Pergunta | Tipos | Clique abre |
|---|---|---|---|---|
| 1 | **Gastos por categoria** | Onde foi o dinheiro no período? | rosca ⭐, barras horizontais, treemap | Transações da categoria |
| 2 | **Receita × despesa** | Sobrou ou faltou em cada mês (12 meses)? | colunas lado a lado + linha do saldo ⭐, linhas | Transações do mês |
| 3 | **Evolução de uma categoria** | Essa categoria está subindo? (12 meses, com a média) | linha ⭐, colunas | Transações do mês |
| 4 | **Ritmo do mês** | Este mês está gastando mais rápido que o anterior? (acumulado dia a dia) | duas linhas ⭐, área | Transações do dia |
| 5 | **Maiores gastos** | Quais foram os 10 maiores gastos do período? | lista ⭐, barras horizontais | O lançamento |
| 6 | **Gastos por tag** | Quanto foi para cada tag? | barras horizontais ⭐, rosca | Transações da tag |
| 16 | **Orçamento do mês** | Como estou em cada orçamento? Ver [Orçamentos](budgets.md) | barras de progresso ⭐ | Tela Orçamentos |

### Contas e cartões

| # | Card | Pergunta | Tipos | Clique abre |
|---|---|---|---|---|
| 7 | **Saldo das contas** | Como os saldos evoluíram (12 meses)? | área empilhada por conta ⭐, linha do total | Extrato da conta |
| 8 | **Faturas por mês** | Quanto veio de fatura em cada mês (12 meses)? A atual, em aberto, aparece destacada. | colunas empilhadas por cartão ⭐, linhas | A fatura |
| 9 | **Recorrentes do mês** | Quanto do mês já está comprometido com fixos, e quanto já foi pago? | barra de progresso ⭐, rosca | Recorrências |
| 15 | **Previsão do mês** | Com quanto as contas fecham o mês? | linha realizada + projetada ⭐, lista do que falta | O lançamento, a recorrência ou a fatura |

### Investimentos

| # | Card | Pergunta | Tipos | Clique abre |
|---|---|---|---|---|
| 10 | **Alocação** | Como a carteira se divide, por classe, instituição ou indexador? | rosca ⭐, treemap, barras | Investimentos filtrado |
| 11 | **Patrimônio** | Quanto eu tenho, somando contas e investimentos (12 meses)? | área empilhada contas + investimentos ⭐, linha | — |
| 12 | **Aportes × resgates** | Quanto entrou e saiu da carteira por mês? | colunas positivas e negativas ⭐ | Movimentos do mês |
| 13 | **Proventos** | Quanto rendeu em proventos por mês? | colunas ⭐, linha | Movimentos do mês |
| 14 | **Vencimentos** | O que vence nos próximos 12 meses? | colunas por mês ⭐, lista | A posição |

### Números (KPIs)

Uma linha de números no topo da Visão geral, sem seletor de tipo:

- **Patrimônio total** (contas + investimentos, na moeda escolhida);
- **Saldo previsto** no fim do mês (card 15), com a diferença para o saldo de hoje; só no mês atual;
- **Gasto do mês**, com a variação contra o mesmo ponto do mês anterior;
- **Taxa de poupança do mês**: (receita − gasto) ÷ receita;
- **Próxima fatura**: valor e vencimento da fatura aberta mais próxima.

## Onde cada card aparece

| Tela | Cards | Período |
|---|---|---|
| **Visão geral** (nova, primeiro item do menu Finanças) | KPIs, 15, 16, 1, 2, 4, 5, 7, 8, 9, 10, 11, 12, 13, 14, 6 | Seletor de mês no topo; os cards de 12 meses terminam no mês escolhido |
| **Transações** | 1, 2, 4; o 3 aparece quando o filtro tem uma categoria só | Os filtros da página |
| **Contas** | 15, 7 | Mês atual; 12 meses |
| **Cartões / Faturas** | 8 | 12 meses |
| **Recorrências** | 9 | Mês atual |
| **Tags** | 6 | Mês atual |
| **Investimentos** | 10, 11, 12, 13, 14 | 12 meses |

Nas páginas, a faixa de cards fica acima da lista e pode ser recolhida. Se ficou recolhida, continua
recolhida (mesma preferência do GR-3). No celular, os cards ficam um embaixo do outro.

## API

Base `/api/v{version}/finances/analytics`. Só leitura, escopada ao usuário. Uma permissão de leitura nova,
no padrão das outras do Finances. Todos recebem `currency` (padrão BRL), e os que trabalham com período
recebem `from` e `to` (datas civis) ou `months` + `until` (mês `yyyy-MM`).

| Método | Rota | Cards | Retorna |
|---|---|---|---|
| GET | `/kpis` | KPIs | `month` e `today`: patrimônio, gasto do mês e do mês anterior até o mesmo dia, receita, próxima fatura |
| GET | `/spending` | 1 | `parentId` (abre as filhas), filtros `accountIds`, `cardIds`, `categoryIds`: gasto por categoria |
| GET | `/spending/tags` | 6 | filtros `accountIds`, `cardIds`: gasto por etiqueta (uma compra com duas etiquetas conta nas duas) |
| GET | `/spending/pace` | 4 | gasto acumulado por dia do mês escolhido e do anterior |
| GET | `/spending/monthly` | 3 | gasto por mês de uma `categoryId`, mais a média |
| GET | `/cash-flow` | 2 | por mês: receita, gasto e saldo |
| GET | `/top-expenses` | 5 | os `limit` (padrão 10) maiores gastos do período |
| GET | `/balances` | 7 | saldo de cada conta no fim de cada mês |
| GET | `/statements` | 8 | total de cada cartão em cada mês de referência, com o status |
| GET | `/recurring` | 9 | valor comprometido no mês e quanto já foi lançado |
| GET | `/forecast` | 15 | `month` e `today`: saldo das contas dia a dia (realizado até hoje, projetado depois), os itens previstos e o saldo previsto |
| GET | `/net-worth` | 11 | por fim de mês: total das contas e valor dos investimentos (o último valor informado até o dia, movido pelos movimentos depois dele) |
| GET | `/investments/flows` | 12, 13 | por mês: aportes, resgates (venda, resgate e vencimento) e proventos, líquidos, nas contas da moeda |
| — | `/positions` (já existe) | 10, 14 | as posições abertas, agrupadas no front por classe, instituição (conta) ou indexador; os vencimentos dos próximos 12 meses |
| GET / PUT | `/views` | — | tipo escolhido e estado recolhido de cada card |

Os cálculos ficam em serviços de leitura na Application, separados do controller. Um GraphQL futuro chama
os mesmos serviços.

## Modelo de dados (migration nova)

- `fin027_chart_view`: `id`, `user_id`, `card_key` varchar(40) (ex.: `spending-by-category`), `view`
  varchar(20) (ex.: `donut`, `bar`), `collapsed` boolean NULL (para as faixas das páginas), `updated_at`.
  Única por (`user_id`, `card_key`). Uma chave desconhecida ou um tipo que o card não aceita volta ao padrão
  na leitura.
- Sem outras tabelas: os gráficos são calculados do ledger, das faturas, das recorrências e dos
  investimentos que já existem. Índices novos só se a medição pedir (o `(user_id, occurred_on)` da `fin008`
  deve cobrir os gastos).

`fin026` fica reservada para a `fin026_market_price` das [cotações](quotes.md).

## Fatias

| Fatia | Entrega |
|---|---|
| **G1** | Biblioteca, o componente de card (título, seletor de tipo, estado vazio, carregando, erro), `fin027` e `/views`; cards 1, 2, 3 e 4 na página Transações |
| **G2** | Tela **Visão geral** com os KPIs (`/kpis`, que só aparecem nela) e os cards de G1; cards 5, 6, 7, 8 e 9 nas telas deles e na Visão geral |
| **G3** | Cards de investimentos 10 a 14 na página Investimentos e na Visão geral |
| **G4** | Previsão do mês (card 15) e o KPI "Saldo previsto", na Visão geral e na faixa de Contas |

## Previsão do mês (card 15)

Decidido com o usuário em 2026-12-02. Responde "com quanto as contas fecham o mês?", na moeda escolhida,
só com as contas (o cartão entra pela fatura).

```
saldo previsto = saldo postado hoje
               + lançamentos ainda por vir no mês (pending, ou postados com data depois de hoje)
               + recorrências das contas que ainda faltam no mês (receita +, gasto −)
               − faturas não pagas que vencem até o fim do mês (o que falta pagar)
```

| # | Regra | Por quê |
|---|---|---|
| PV-1 | **Recorrência entra pelo que falta**: das ocorrências do mês, tiram-se as que já viraram lançamento (postado ou agendado) ligado a ela; cada uma que falta vale o valor da recorrência. | Não contar duas vezes a conta de luz que já foi lançada. |
| PV-2 | **Recorrência no cartão fica fora**; a compra no cartão só entra pela fatura. | O dinheiro sai da conta no pagamento da fatura. |
| PV-3 | **Recorrência sem valor** aparece na lista como "valor a definir" e não entra no total; a de valor estimado entra, marcada "~". | Um número inventado esconde a dúvida. |
| PV-4 | **O que já devia ter acontecido** (agendado, ocorrência ou fatura com data passada e ainda não lançado/pago) entra hoje. | Continua a sair do caixa, só atrasado. |
| PV-5 | **Só o mês atual tem projeção.** Um mês passado mostra o saldo realizado; um mês futuro mostra o estado vazio. | Projetar meses à frente pede as recorrências dos meses do meio; fica para depois. |
| PV-6 | **Propostas da caixa de entrada** (importações) ficam fora. | Ainda não foram aceitas. |

Cada endpoint tem testes de integração com um ledger montado no teste. Casos que não podem faltar:
compra no cartão + pagamento da fatura conta uma vez só (GR-5); estorno abate a categoria; `pending` e
`void` ficam fora; outra moeda fica fora (GR-9); categoria filha soma na mãe (GR-8). No front, um teste do
card: trocar o tipo salva a preferência e redesenha, e sem dados mostra o estado vazio.

## Ideias futuras

- **Dashboard montável** (pedido do usuário): adicionar, remover e reordenar cards, e criar um card
  escolhendo a medida, o agrupamento, o período e os filtros. É aqui que um **GraphQL** de leitura faz
  sentido, e onde ele pode virar pacote do tars. Reaproveita o componente de card e os serviços de
  agregação do GR-4.
- ~~Ocultar valores (modo privacidade)~~: feito. Botão de olho no cabeçalho de cada tela do Finances com valores; `formatMoney`/`formatMoneyCompact` passam a mostrar `R$ ••••` (números, tabelas, eixos e dicas dos gráficos). Porcentagens, datas e nomes ficam; o formato dos gráficos fica. Lembrado neste navegador (`localStorage`).
- ~~Orçamento por categoria~~: virou [Orçamentos](budgets.md) (card 16).
- Conversão para reais nos gráficos, quando a parte 3 existir.
