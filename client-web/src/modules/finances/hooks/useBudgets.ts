import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { financeKeys } from './queryKeys'
import * as service from '../services/budgets.service'

// Under the analytics keys, so a new or changed transaction refreshes the budgets too.
export function useBudgets(currency: string, month: string, today: string, enabled = true) {
  return useQuery({
    queryKey: financeKeys.analytics('budgets', { currency, month, today }),
    queryFn: () => service.getBudgets(currency, month, today),
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useSetBudget() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ categoryId, currency, month, amount }: { categoryId: string; currency: string; month: string; amount: number | null }) =>
      service.setBudget(categoryId, currency, month, amount),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [...financeKeys.transactions(), 'analytics', 'budgets'] }),
  })
}
