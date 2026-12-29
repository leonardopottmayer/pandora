# Coleções

[← Voltar ao índice](README.md) · Aggregates: `Collection`, `CollectionTransaction` · Tabelas: `fin030`, `fin031`

---

Uma **coleção** é uma caixinha onde o usuário põe lançamentos para ver quanto somam: uma viagem, uma
reforma, uma festa. Agrupa receitas além de gastos, não importa a conta, o cartão, a categoria ou a data.
Uma [tag](categories-and-tags.md#tags-fin004_tag--fin005_tag_link) descreve um lançamento; uma coleção
responde "quanto isso me custou?".

## Regras

- Uma coleção tem `name` (1 a 100 caracteres, único por usuário, sem distinguir maiúsculas) e `color`
  opcional. Não tem período nem limite.
- Um lançamento pode estar em **quantas coleções quiser**, e qualquer lançamento pode entrar, seja qual for
  o tipo ou o status.
- Incluir é idempotente: o lançamento que já está na coleção é ignorado. Se um id do pedido não existe ou é
  de outro usuário, nada é incluído (`404`).
- Excluir uma coleção remove só os vínculos (`ON DELETE CASCADE`); os lançamentos ficam.
- Em compra parcelada, as coleções escolhidas na criação valem para **todas as parcelas**. Depois, cada
  parcela é um lançamento próprio, incluído ou removido separadamente.

## Totais

Por moeda: `spent` (gasto), `earned` (recebido), `balance` (recebido − gasto) e o gasto por categoria de
primeiro nível. Usam o cálculo dos gráficos (`LedgerAnalytics`): só contam receitas, despesas e estornos
**efetivados**, e um estorno abate do gasto. Transferências e pagamentos de fatura podem estar na coleção,
mas não somam nada. `transactionCount` conta tudo que está nela.

## Telas

- **Coleções** (Dia a dia): cada coleção com o tamanho, o gasto, o recebido e o saldo. A linha abre a
  coleção.
- **Página da coleção:** os totais, o gasto por categoria e os lançamentos. A linha abre o lançamento; o
  menu dela o remove da coleção. *Novo lançamento* já começa dentro dela.
- **Transações:** selecione linhas e *Adicionar à coleção*, que também pode criar uma na hora. A seleção
  continua ao trocar de mês ou de filtro, então dá para juntar lançamentos de vários meses. "Mais filtros"
  filtra por coleção (qualquer uma das escolhidas).
- **Formulário e painel do lançamento:** um campo Coleções. O do painel salva assim que muda.

## API

| Método | Rota | Propósito |
|---|---|---|
| GET / POST | `/collections` | Listar com totais (mais novas primeiro) / criar |
| GET / PUT / DELETE | `/collections/{id}` | Uma com totais / renomear ou trocar a cor / excluir |
| POST | `/collections/{id}/transactions` | Incluir `transactionIds`; responde quantos eram novos |
| POST | `/collections/{id}/transactions/remove` | Remover `transactionIds`; responde quantos saíram |
| GET / PUT | `/transactions/{id}/collections` | Ids das coleções de um lançamento / substituir |
| GET | `/transactions?collections=` | O ledger filtrado por qualquer uma das coleções; com `tags`, precisa atender aos dois |
| POST | `/transactions` | `collectionIds` põe o novo lançamento, ou todas as parcelas, nelas |

Permissões: `finances.collections.{read,create,update,delete,assign}`. `assign` cobre incluir, remover e o
`collectionIds` da criação (`403 Collections.AssignDenied`).

Tools MCP: `finances_list_collections`, `finances_get_collection`, `finances_create_collection`,
`finances_update_collection`, `finances_delete_collection`, `finances_add_collection_transactions`,
`finances_remove_collection_transactions`, `finances_get_transaction_collections`,
`finances_set_transaction_collections`; `finances_list_transactions` aceita `collections` e
`finances_create_transaction` aceita `collectionIds`.

## Auditoria

Na entidade `collection`: `collection.created`, `collection.updated`, `collection.deleted` (guarda os ids
do que estava nela), `collection.transactions-added`, `collection.transactions-removed`.
