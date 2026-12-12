import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  MonthForecastDto,
  InvestmentFlowMonthDto,
  NetWorthMonthDto,
  AnalyticsFilter,
  CashFlowMonthDto,
  CategoryAmountDto,
  CategoryTrendDto,
  ChartViewDto,
  AccountBalancesDto,
  FinanceKpisDto,
  RecurringProgressDto,
  StatementTotalDto,
  TagAmountDto,
  TopExpenseDto,
  SpendingPaceDto,
} from '../models'

const BASE = '/api/v1.0/finances/analytics'

export async function getSpendingByCategory(
  filter: AnalyticsFilter,
  period: { from: string; to: string; parentId?: string },
): Promise<CategoryAmountDto[]> {
  const { data } = await apiClient.get<CategoryAmountDto[]>(`${BASE}/spending`, { params: { ...filter, ...period } })
  return withNumbers(data, NUMBER_FIELDS)
}

/** `until` is any day of the last month; the months before it come first. */
export async function getCashFlow(filter: AnalyticsFilter, until: string, months: number): Promise<CashFlowMonthDto[]> {
  const { data } = await apiClient.get<CashFlowMonthDto[]>(`${BASE}/cash-flow`, { params: { ...filter, until, months } })
  return withNumbers(data, NUMBER_FIELDS)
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
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getSpendingPace(filter: AnalyticsFilter, month: string): Promise<SpendingPaceDto> {
  const { data } = await apiClient.get<SpendingPaceDto>(`${BASE}/spending/pace`, { params: { ...filter, month } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getChartViews(): Promise<ChartViewDto[]> {
  const { data } = await apiClient.get<ChartViewDto[]>(`${BASE}/views`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function saveChartView(cardKey: string, body: { view?: string; collapsed?: boolean }): Promise<ChartViewDto> {
  const { data } = await apiClient.put<ChartViewDto>(`${BASE}/views/${cardKey}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

type Places = Pick<AnalyticsFilter, 'currency' | 'accountIds' | 'cardIds'>

export async function getSpendingByTag(filter: Places, period: { from: string; to: string }): Promise<TagAmountDto[]> {
  const { data } = await apiClient.get<TagAmountDto[]>(`${BASE}/spending/tags`, { params: { ...filter, ...period } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getTopExpenses(filter: Places, period: { from: string; to: string }, limit: number): Promise<TopExpenseDto[]> {
  const { data } = await apiClient.get<TopExpenseDto[]>(`${BASE}/top-expenses`, { params: { ...filter, ...period, limit } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getAccountBalances(currency: string, until: string, months: number): Promise<AccountBalancesDto> {
  const { data } = await apiClient.get<AccountBalancesDto>(`${BASE}/balances`, { params: { currency, until, months } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getStatementTotals(currency: string, until: string, months: number): Promise<StatementTotalDto[]> {
  const { data } = await apiClient.get<StatementTotalDto[]>(`${BASE}/statements`, { params: { currency, until, months } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getRecurringProgress(currency: string, month: string): Promise<RecurringProgressDto> {
  const { data } = await apiClient.get<RecurringProgressDto>(`${BASE}/recurring`, { params: { currency, month } })
  return withNumbers(data, NUMBER_FIELDS)
}

/** `today` is the user's today (their time zone): it cuts the month's spending. */
export async function getKpis(currency: string, month: string, today: string): Promise<FinanceKpisDto> {
  const { data } = await apiClient.get<FinanceKpisDto>(`${BASE}/kpis`, { params: { currency, month, today } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getNetWorth(currency: string, until: string, months: number): Promise<NetWorthMonthDto[]> {
  const { data } = await apiClient.get<NetWorthMonthDto[]>(`${BASE}/net-worth`, { params: { currency, until, months } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getInvestmentFlows(currency: string, until: string, months: number): Promise<InvestmentFlowMonthDto[]> {
  const { data } = await apiClient.get<InvestmentFlowMonthDto[]>(`${BASE}/investments/flows`, { params: { currency, until, months } })
  return withNumbers(data, NUMBER_FIELDS)
}

/** `today` is the user's today (their time zone): realized up to it, projected after it. */
export async function getMonthForecast(currency: string, month: string, today: string): Promise<MonthForecastDto> {
  const { data } = await apiClient.get<MonthForecastDto>(`${BASE}/forecast`, { params: { currency, month, today } })
  return withNumbers(data, NUMBER_FIELDS)
}
