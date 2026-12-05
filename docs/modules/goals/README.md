# Goals Module

> Everything the user wants to measure — habits, limits and targets with a deadline — inside the Pandora
> modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: G1 implemented** (manual goals, entries, Today panel, goal detail). Finances, reminders and
> the Assistant come next — see [product-plan.md](en/product-plan.md).

A goal is a number, a rule and a period: "at least 3 L of water a day", "at most R$ 600 on delivery a
month", "weigh 78 kg by June". The user logs entries on any day (yesterday included), and the Today
panel shows where every goal stands: met, on pace, behind, over, with its streak and history.

## How this documentation is organized

Like Files and Admin, Goals does not have the per-topic set yet: the [product plan](en/product-plan.md)
([pt-BR](pt-BR/product-plan.md)) holds the concepts, the rules GO-1 to GO-9, the data model, the API,
the screens and the phases G1–G4.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Goals.*`, schema `goals`, tables `goa001`–`goa003`.
- **Frontend:** `client-web/src/modules/goals`; the period, status, pace, streak and projection math is
  in `lib/goals.ts`, with its tests.
- **Permissions:** `goals.goals.*` and `goals.entries.*`, under the `goals` feature flag.
