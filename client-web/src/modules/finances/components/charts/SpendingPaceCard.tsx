import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { AreaChartOutlined, LineChartOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useSpendingPace } from '../../hooks/useAnalytics'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import type { AnalyticsFilter } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'

/**
 * Card 4: spending accumulated day by day this month against the month before. The current month stops at
 * today, so a flat line to day 31 never pretends the rest of the month was spent.
 */
export function SpendingPaceCard({ filter, month, today }: { filter: AnalyticsFilter; month: Dayjs; today: Dayjs }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useSpendingPace(filter, month.format('YYYY-MM-DD'))

  const thisMonth = month.format('MMMM')
  const lastMonth = month.subtract(1, 'month').format('MMMM')
  const lastDay = month.isSame(today, 'month') ? today.date() : month.isAfter(today, 'month') ? 0 : Infinity
  const current = (data?.current ?? []).slice(0, lastDay).map((value, i) => ({ day: i + 1, series: thisMonth, value }))
  const previous = (data?.previous ?? []).map((value, i) => ({ day: i + 1, series: lastMonth, value }))
  const points = [...previous, ...current]

  const common = {
    data: points,
    xField: 'day',
    yField: 'value',
    colorField: 'series',
    // This month takes the accent; the month before steps back.
    scale: { color: { domain: [thisMonth, lastMonth], range: [token.colorPrimary, token.colorTextQuaternary] }, x: { type: 'linear' } },
    axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) }, x: { title: false } },
    tooltip: { title: (d: { day: number }) => `${t('finances.charts.day')} ${d.day}`, items: [{ channel: 'y', valueFormatter: (v: number) => formatMoney(v, filter.currency) }] },
    legend: { color: { position: 'top' } },
  }

  function chart(view: string): ChartSpec {
    if (view === 'area') return { type: 'area', config: { ...common, style: { fillOpacity: 0.25 } } }
    return { type: 'line', config: common }
  }

  return (
    <ChartCard
      cardKey="spending-pace"
      title={t('finances.charts.pace')}
      views={[
        { key: 'lines', icon: <LineChartOutlined />, label: t('finances.charts.views.lines') },
        { key: 'area', icon: <AreaChartOutlined />, label: t('finances.charts.views.area') },
      ]}
      loading={isLoading}
      error={isError}
      empty={points.every((p) => p.value === 0)}
      emptyText={t('finances.charts.noSpending')}
      chart={chart}
    />
  )
}
