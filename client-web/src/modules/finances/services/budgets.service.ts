import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { BudgetsDto } from '../models'

const BASE = '/api/v1.0/finances/budgets'

/** `today` is the user's today (their time zone): the even pace and the projection count the days up to it. */
export async function getBudgets(currency: string, month: string, today: string): Promise<BudgetsDto> {
  const { data } = await apiClient.get<BudgetsDto>(BASE, { params: { currency, month, today } })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Sets the budget from `month` on; `amount` null removes it from that month on. */
export async function setBudget(categoryId: string, currency: string, month: string, amount: number | null): Promise<void> {
  await apiClient.put(`${BASE}/${categoryId}`, { month, amount }, { params: { currency } })
}
