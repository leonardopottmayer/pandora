import { apiClient } from '@/lib/api/client'
import type {
  AnalyticsFilter,
  CashFlowMonthDto,
  CategoryAmountDto,
  CategoryTrendDto,
  ChartViewDto,
  SpendingPaceDto,
} from '../models'

const BASE = '/api/v1.0/finances/analytics'

export async function getSpendingByCategory(
  filter: AnalyticsFilter,
  period: { from: string; to: string; parentId?: string },
): Promise<CategoryAmountDto[]> {
  const { data } = await apiClient.get<CategoryAmountDto[]>(`${BASE}/spending`, { params: { ...filter, ...period } })
  return data
}

/** `until` is any day of the last month; the months before it come first. */
export async function getCashFlow(filter: AnalyticsFilter, until: string, months: number): Promise<CashFlowMonthDto[]> {
  const { data } = await apiClient.get<CashFlowMonthDto[]>(`${BASE}/cash-flow`, { params: { ...filter, until, months } })
  return data
}

export async function getCategoryTrend(
  filter: Omit<AnalyticsFilter, 'categoryIds'>,
  categoryId: string,
  until: string,
  months: number,
): Promise<CategoryTrendDto> {
  const { data } = await apiClient.get<CategoryTrendDto>(`${BASE}/spending/monthly`, {
    params: { ...filter, categoryId, until, months },
  })
  return data
}

export async function getSpendingPace(filter: AnalyticsFilter, month: string): Promise<SpendingPaceDto> {
  const { data } = await apiClient.get<SpendingPaceDto>(`${BASE}/spending/pace`, { params: { ...filter, month } })
  return data
}

export async function getChartViews(): Promise<ChartViewDto[]> {
  const { data } = await apiClient.get<ChartViewDto[]>(`${BASE}/views`)
  return data
}

export async function saveChartView(cardKey: string, body: { view?: string; collapsed?: boolean }): Promise<ChartViewDto> {
  const { data } = await apiClient.put<ChartViewDto>(`${BASE}/views/${cardKey}`, body)
  return data
}
