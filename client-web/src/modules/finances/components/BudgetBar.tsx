import { theme } from 'antd'
import type { BudgetStatusDto } from '../models'
import { budgetColor } from '../lib/budgets'

/** How much of a budget went, with a tick where an even pace would be today. */
export function BudgetBar({ budget }: { budget: Pick<BudgetStatusDto, 'amount' | 'spent' | 'expected'> }) {
  const { token } = theme.useToken()
  const width = (v: number) => `${Math.min(100, Math.max(0, (v / budget.amount) * 100))}%`
  return (
    <div className="relative h-2 w-full overflow-hidden rounded-full" style={{ background: token.colorFillSecondary }}>
      <div className="h-full rounded-full" style={{ width: width(budget.spent), background: budgetColor(budget.spent, budget.amount, token) }} />
      {budget.expected > 0 && budget.expected < budget.amount && (
        <div className="absolute inset-y-0 w-0.5" style={{ left: width(budget.expected), background: token.colorText, opacity: 0.45 }} />
      )}
    </div>
  )
}
