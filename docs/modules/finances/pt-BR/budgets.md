# Orçamentos

> **Status:** desenho aprovado com o usuário em 2026-12-02, em construção. Ideia que vinha de
> [Gráficos](charts.md#ideias-futuras) ("orçamento por categoria, desenhado contra o gasto no card 1").

## Objetivo

Responder "quanto posso gastar em cada categoria este mês, e como estou indo?". O usuário define um valor
mensal por categoria de despesa; o Finances mostra quanto já foi gasto, o ritmo esperado até hoje e para
onde o mês caminha.

## Decisões

| Tema | Decisão |
|---|---|
| Mudança de valor | **Vigência**: um valor vale a partir de um mês até a próxima mudança. Os meses passados continuam mostrando o valor da época. |
| Sobra do mês | **Não acumula**: todo mês começa do zero. |
| Onde aparece | Tela **Orçamentos** no menu do Finances, card **Orçamento do mês** (16) na Visão geral e "x% do orçamento" na dica do card 1. |
| Aviso | **Só visual** por agora: amarelo a partir de 80%, vermelho a partir de 100%. Aviso pelo Channels fica para depois. |

## Regras

| # | Regra | Por quê |
|---|---|---|
| OR-1 | Só **categoria de despesa** aceita orçamento, uma por categoria e moeda. | Receita não se orça; moedas nunca se somam (GR-9). |
| OR-2 | O **gasto** é o do card 1: lançamentos postados no mês, na moeda, compra soma e estorno abate, a compra no cartão conta uma vez só (GR-5). | O mesmo número nas duas telas. |
| OR-3 | O gasto da **filha soma na mãe** (GR-8). Mãe e filha podem ter orçamentos próprios; cada um mede o seu. | Orçar "Moradia" inteira e, dentro dela, "Aluguel". |
| OR-4 | O **total** soma os orçamentos cuja mãe não tem orçamento, e o gasto dessas mesmas categorias. | Não contar "Aluguel" duas vezes quando "Moradia" já tem orçamento. |
| OR-5 | **Ritmo esperado** até hoje = orçado × dia de hoje ÷ dias do mês. Mês passado: esperado = orçado. Mês futuro: esperado = 0. **Sem projeção de fim de mês**: a linear (gasto ÷ dias × mês) estoura com contas fixas no começo do mês (decidido com o usuário em 2026-12-02). | A barra mostra se o gasto está à frente do mês, sem inventar um número. |
| OR-6 | **Mudar o valor** num mês grava uma vigência que começa nele; **remover** grava uma vigência vazia, que tira o orçamento desse mês em diante. | O passado fica como estava. |

Cores da barra: até 79% normal, de 80% a 99% aviso (amarelo), 100% ou mais erro (vermelho).

## Modelo de dados (migration nova)

`finances.fin028_budget`: uma linha por vigência.

| Coluna | Tipo | Nota |
|---|---|---|
| `id` | uuid | v7 |
| `user_id` | uuid | |
| `category_id` | uuid | categoria do sistema ou do usuário, como em `fin007` |
| `currency` | char(3) | |
| `starts_on` | date | primeiro dia do mês em que passa a valer |
| `amount` | numeric(18,2) null | null = sem orçamento desse mês em diante (OR-6) |
| `created_at`, `updated_at` | timestamptz | |

Único em `(user_id, category_id, currency, starts_on)`. O valor de um mês é o da vigência com o maior
`starts_on` até ele.

## API

| Método | Rota | Descrição |
|---|---|---|
| GET | `/budgets?month=&today=&currency=BRL` | Orçamentos do mês: por categoria, orçado, gasto, esperado até hoje; e o total (OR-4) |
| PUT | `/budgets/{categoryId}?currency=BRL` | Body `{ month, amount }`: grava a vigência que começa no mês; `amount` nulo remove (OR-6) |

Permissões novas: `finances.budgets.read` e `finances.budgets.update`.

## Telas

- **Orçamentos** (`/finances/budgets`, no menu depois de Visão geral): seletor de mês e de moeda; uma
  linha por categoria com orçamento (nome, barra do gasto com a marca do ritmo esperado, "R$ x de R$ y",
  e a % usada), com menu Editar e Remover; botão **Novo orçamento** (categoria de despesa + valor). O total
  no topo: orçado, gasto e o que sobra (ou quanto passou), com o ritmo esperado até hoje.
- **Card 16, Orçamento do mês** (Visão geral, depois do card 15): as barras das categorias, as mais
  apertadas primeiro; o total no canto. Clique abre a tela Orçamentos.
- **Card 1**: a dica de uma categoria com orçamento mostra o orçado e quanto já foi usado ("R$ 200,00 · 65% usado").

## Testes

Integração: o gasto bate com o card 1 (compra no cartão + fatura uma vez, estorno abate, outra moeda
fora); filha soma na mãe e o total não conta duas vezes (OR-4); mudar o valor num mês não altera o mês
anterior; remover tira daquele mês em diante; esperado do mês atual, passado e futuro (OR-5);
categoria de receita é recusada. Front: as faixas de cor (`budgetColor`).

## Depois

Aviso pelo Channels ao passar de 80% e de 100%; sobra acumulada; orçamento por etiqueta; orçamento anual;
metas de economia.
