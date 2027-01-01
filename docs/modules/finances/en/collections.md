# Collections

[← Back to index](../README.md) · Aggregates: `Collection`, `CollectionTransaction` · Tables: `fin030`, `fin031`

---

A **collection** is a box the user puts transactions in to see what they add up to: a trip, a
renovation, a party. It groups income as well as spending, whatever the account, card, category or date.
A [tag](categories-and-tags.md#tags-fin004_tag--fin005_tag_link) describes an entry; a collection answers
"how much did this cost me?".

## Rules

- A collection has a `name` (1 to 100 characters, unique per user, case-insensitive) and an optional
  `color`. It has no period and no limit.
- A transaction can be in **any number** of collections, and any transaction can go in, whatever its kind
  or status.
- Adding is idempotent: a transaction already in the collection is skipped. If one id in a request does not
  exist or is another user's, nothing is added (`404`).
- Deleting a collection removes only its links (`ON DELETE CASCADE`); the transactions stay.
- In an installment purchase, the collections chosen on creation apply to **every installment**. Afterwards
  each installment is its own transaction, added or removed separately.

## Totals

Per currency: `spent`, `earned`, `balance` (earned − spent) and the spending per top-level category. They
use the calculation of the charts (`LedgerAnalytics`), so only **posted** income, expenses and refunds
count, and a refund takes away from the spending. Transfers and statement payments can be in a collection
but add nothing. `transactionCount` counts everything in it.

## Screens

- **Collections** (Day to day): each collection with its size, spent, received and balance. A row opens the
  collection.
- **A collection's page:** the totals, the spending by category and the transactions. A row opens the
  transaction; its menu takes it out of the collection. *New transaction* starts already inside it.
- **Transactions:** select rows and *Add to collection*, which can also create one on the spot. The
  selection survives a change of month or filter, so entries of several months can go together. "More
  filters" filters by collection (any of the chosen ones).
- **Transaction form and drawer:** a Collections field. The drawer's saves as soon as it changes.

## API

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/collections` | List with totals (newest first) / create |
| GET / PUT / DELETE | `/collections/{id}` | One with totals / rename or recolor / delete |
| POST | `/collections/{id}/transactions` | Add `transactionIds`; answers how many were new |
| POST | `/collections/{id}/transactions/remove` | Take `transactionIds` out; answers how many left |
| GET / PUT | `/transactions/{id}/collections` | The collection ids of one transaction / replace them |
| GET | `/transactions?collections=` | The ledger filtered by any of the collections; with `tags`, both must match |
| POST | `/transactions` | `collectionIds` puts the new entry, or every installment, in them |

Permissions: `finances.collections.{read,create,update,delete,assign}`. `assign` covers adding, removing
and `collectionIds` on creation (`403 Collections.AssignDenied`).

MCP tools: `finances_list_collections`, `finances_get_collection`, `finances_create_collection`,
`finances_update_collection`, `finances_delete_collection`, `finances_add_collection_transactions`,
`finances_remove_collection_transactions`, `finances_get_transaction_collections`,
`finances_set_transaction_collections`; `finances_list_transactions` takes `collections` and
`finances_create_transaction` takes `collectionIds`.

## Audit

On the entity `collection`: `collection.created`, `collection.updated`, `collection.deleted` (keeps the
ids of what was in it), `collection.transactions-added`, `collection.transactions-removed`.
