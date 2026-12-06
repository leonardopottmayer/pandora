# Finances: investments

## The model

asset class → asset → **position** (an asset held in an account) → **movements**.

- `finances_list_asset_classes`: each class has a `behavior`. `unit` (stock, FII, ETF, BDR, fund,
  crypto...) is quantity and average cost, one open position per asset per account. `application`
  (CDB, LCI, LCA, treasury, debenture, savings...) is fixed income, **one position per application**.
- `finances_create_asset`: class, name, ISO currency; issuer and ticker optional.
- Any account can hold positions, a checking account included. Account total = cash + positions.

## Opening a position

`finances_create_position` with its first movement:

- `kind: "opening"`: already held; **no cash moves** (the money left in the past).
- `kind: "buy"`: bought now; the account pays for it.
- `application`: `investedAmount`, `occurredOn` (the application date), `index` (`cdi`, `selic`,
  `ipca`, `pre`, `other`), `indexPercent` (100 for 100% of the index), `spreadRate` (the `6` in
  IPCA + 6), `maturityOn`, and on an opening `currentValue`.
- `unit`: `quantity` and `averageCost` (opening) or `unitPrice` (buy), plus `costs`.

## Movements move cash

`finances_add_position_movement` records what happened, and each movement that moves money creates
its own entry on the account:

| Movement | Ledger entry on the account |
|---|---|
| `buy` (a contribution to an application: `grossAmount`) | `investment-contribution`: amount + costs, leaves the account |
| `sell`, `redemption`, `maturity` | `investment-redemption`: net amount, enters the account |
| `income` (`incomeKind`: dividend, interest-on-equity, rent, coupon, other) | `yield`: gross − tax, enters the account |
| `opening`, `split`, `come-cotas` | none |

Do not also create those entries with `finances_create_transaction`: they would count twice.
`finances_undo_position_movement` undoes the latest movement (and its entry); call it again for the one
before.

## Yield that stays inside

Fixed income grows inside the application; nothing is paid out. Record it by reporting what the
position is worth: `finances_report_position_values` with `valuedOn` and `items: [{ positionId,
value }]`, where `value` is the **total** current value (invested + accrued). `income` is only for
money actually paid into the account (dividends, coupons).

The current value read back is the latest reported value plus the movements after it.
