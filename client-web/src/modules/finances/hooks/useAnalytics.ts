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
