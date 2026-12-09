# OData (P3)

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** planned. Started 2026-12-06.

## Goal

All of the user's Pandora data readable through OData: Excel and Power BI build reports with an API key,
and agents and scripts run free queries. Read only.

## Decisions

- Inside the current backend, under `/api/odata/{module}`; every module with user data, Finances first.
- Each entity set requires the existing read permission for its subject; `$expand` also requires the
  expanded set's permission; no links between modules; no per-table permissions.
- New permission `identity.odata.read` in the default role (Admin denies it per user); a global Admin
  flag turns OData off.
- The key comes as `X-Api-Key` or as the Basic password, Basic only under `/api/odata`; never in the URL.
- Limits: 1,000 rows per page, `$expand` 2 levels, 30 s per query.
- Secrets (credentials, tokens, hashes) and technical tables are never exposed; Identity, Admin,
  Assistant and Files are out.
- Tars gets `Pottmayer.Tars.Web.OData` (limits, `$expand` check) and Basic-with-key in its API key
  scheme.

## Steps

| Step | What | State |
|---|---|---|
| O0 | Tars package and Basic with key; release | planned |
| O1 | Pandora infra and Finances | planned |
| O2 | Goals | planned |
| O3 | Agenda | planned |
| O4 | Notes | planned |
| O5 | Communications | planned |
| O6 | Channels and Integrations | planned |
| O7 | Projects and Whiteboards (sets deferred from their projects) | planned |
| O8 | Stable docs | planned |

## Outcome

Filled when done.
