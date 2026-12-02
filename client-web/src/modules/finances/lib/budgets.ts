import type { GlobalToken } from 'antd'

/** Warning from 80% of the budget, error from 100% (budgets.md). */
export function budgetColor(spent: number, amount: number, token: GlobalToken) {
  const share = spent / amount
  return share >= 1 ? token.colorError : share >= 0.8 ? token.colorWarning : token.colorPrimary
}
