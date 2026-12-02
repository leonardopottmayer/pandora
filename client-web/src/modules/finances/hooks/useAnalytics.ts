import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { financeKeys } from './queryKeys'
import type { AnalyticsFilter, ChartViewDto } from '../models'
import * as service from '../services/analytics.service'

// Keeping the previous data while new filters load stops the cards from blinking to a skeleton.

export function useSpendingByCategory(filter: AnalyticsFilter, period: { from: string; to: string; parentId?: string }) {
  const params = { ...filter, ...period }
  return useQuery({
    queryKey: financeKeys.analytics('spending', params),
    queryFn: () => service.getSpendingByCategory(filter, period),
    placeholderData: keepPreviousData,
  })
}

export function useCashFlow(filter: AnalyticsFilter, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('cash-flow', { ...filter, until, months }),
    queryFn: () => service.getCashFlow(filter, until, months),
    placeholderData: keepPreviousData,
  })
}

export function useCategoryTrend(filter: AnalyticsFilter, categoryId: string | null, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('category-trend', { ...filter, categoryId, until, months }),
    queryFn: () => service.getCategoryTrend(filter, categoryId!, until, months),
    enabled: !!categoryId,
    placeholderData: keepPreviousData,
  })
}

export function useSpendingPace(filter: AnalyticsFilter, month: string) {
  return useQuery({
    queryKey: financeKeys.analytics('pace', { ...filter, month }),
    queryFn: () => service.getSpendingPace(filter, month),
    placeholderData: keepPreviousData,
  })
}

export function useChartViews() {
  return useQuery({ queryKey: financeKeys.chartViews(), queryFn: service.getChartViews, staleTime: Infinity })
}

/** Saves a card's view; the cache changes first, so the chart redraws without waiting for the server. */
export function useSaveChartView() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ cardKey, ...body }: { cardKey: string; view?: string; collapsed?: boolean }) =>
      service.saveChartView(cardKey, body),
    onMutate: ({ cardKey, view, collapsed }) => {
      queryClient.setQueryData<ChartViewDto[]>(financeKeys.chartViews(), (views = []) => {
        const current = views.find((v) => v.cardKey === cardKey) ?? { cardKey, view: null, collapsed: null }
        const next = { ...current, view: view ?? current.view, collapsed: collapsed ?? current.collapsed }
        return [...views.filter((v) => v.cardKey !== cardKey), next]
      })
    },
    onError: () => queryClient.invalidateQueries({ queryKey: financeKeys.chartViews() }),
  })
}

type Places = Pick<AnalyticsFilter, 'currency' | 'accountIds' | 'cardIds'>

export function useSpendingByTag(filter: Places, period: { from: string; to: string }) {
  return useQuery({
    queryKey: financeKeys.analytics('tags', { ...filter, ...period }),
    queryFn: () => service.getSpendingByTag(filter, period),
    placeholderData: keepPreviousData,
  })
}

export function useTopExpenses(filter: Places, period: { from: string; to: string }, limit = 10) {
  return useQuery({
    queryKey: financeKeys.analytics('top-expenses', { ...filter, ...period, limit }),
    queryFn: () => service.getTopExpenses(filter, period, limit),
    placeholderData: keepPreviousData,
  })
}

export function useAccountBalancesOverTime(currency: string, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('balances', { currency, until, months }),
    queryFn: () => service.getAccountBalances(currency, until, months),
    placeholderData: keepPreviousData,
  })
}

export function useStatementTotals(currency: string, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('statements', { currency, until, months }),
    queryFn: () => service.getStatementTotals(currency, until, months),
    placeholderData: keepPreviousData,
  })
}

export function useRecurringProgress(currency: string, month: string) {
  return useQuery({
    queryKey: financeKeys.analytics('recurring', { currency, month }),
    queryFn: () => service.getRecurringProgress(currency, month),
    placeholderData: keepPreviousData,
  })
}

export function useFinanceKpis(currency: string, month: string, today: string) {
  return useQuery({
    queryKey: financeKeys.analytics('kpis', { currency, month, today }),
    queryFn: () => service.getKpis(currency, month, today),
    placeholderData: keepPreviousData,
  })
}

export function useNetWorth(currency: string, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('net-worth', { currency, until, months }),
    queryFn: () => service.getNetWorth(currency, until, months),
    placeholderData: keepPreviousData,
  })
}

export function useInvestmentFlows(currency: string, until: string, months = 12) {
  return useQuery({
    queryKey: financeKeys.analytics('investment-flows', { currency, until, months }),
    queryFn: () => service.getInvestmentFlows(currency, until, months),
    placeholderData: keepPreviousData,
  })
}

export function useMonthForecast(currency: string, month: string, today: string) {
  return useQuery({
    queryKey: financeKeys.analytics('forecast', { currency, month, today }),
    queryFn: () => service.getMonthForecast(currency, month, today),
    placeholderData: keepPreviousData,
  })
}
