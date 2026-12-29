# Finances: collections

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** built, in review. Opened on 2026-12-29. The stable description is [Collections](../../modules/finances/en/collections.md).

## Goal

A box to put transactions in: "Beach 2026/27" holds everything spent on the trip, whatever the account,
card or category, and shows the total.

## Decisions

Chosen by the user on 2026-12-29:

- Separate from tags: same mechanics, another purpose.
- Named **Collections** ("Coleções"), because it groups income as well as spending.
- A transaction can be in **several** collections.
- No period and no spending limit: only a name and a color.
- Amounts follow the rules the Finances screens already use. No new calculation rule.

## How it works

- **Data:** `fin030_collection` (name unique per user, color) and `fin031_collection_transaction`
  (`collection_id`, `transaction_id`, unique pair). Deleting a collection removes only the links.
- **API:** CRUD on `/collections`; add and remove transactions in bulk; `GET /transactions` filters by
  collection. Permissions `finances.collections.*`, audit events and MCP tools, as for tags.
- **Totals:** spent, received and balance per currency, with the same calculation as the charts
  (`LedgerAnalytics`): posted income, expenses and refunds; transfers and statement payments do not count.
- **Screens:** the list of collections; a collection's page with the totals, spending by category and its
  transactions; on the transactions list, select several and "Add to collection"; a Collections field on
  the transaction form and drawer. With installments, the form's choice applies to every installment.

## Steps

| Step | What | State |
|---|---|---|
| C1 | Backend: migrations, API, totals, tools, tests | built |
| C2 | Screens, stable docs of Finances | built |
