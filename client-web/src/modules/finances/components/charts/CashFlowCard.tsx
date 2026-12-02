import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { BarChartOutlined, LineChartOutlined } from '@ant-design/icons'
import { useCashFlow } from '../../hooks/useAnalytics'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import type { AnalyticsFilter } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'

/**
 * Card 2: income and spending in each of the 12 months ending in `until`'s month. Clicking a month hands it
 * to the screen (`yyyy-MM`).
 */
export function CashFlowCard({
  filter,
  until,
  onSelectMonth,
}: {
  filter: AnalyticsFilter
  until: string
  onSelectMonth?: (month: string) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useCashFlow(filter, until)

  const income = t('finances.charts.income')
  const expense = t('finances.charts.expense')
  const net = t('finances.charts.net')
  const months = data ?? []
  const label = (month: string) => formatMonthShort(month)
  const byLabel = new Map(months.map((m) => [label(m.month), m.month]))

  // Money in is green and money out is red everywhere in Pandora; the balance takes the accent.
  const color = (withNet: boolean) => ({
    domain: withNet ? [income, expense, net] : [income, expense],
    range: [token.colorSuccess, token.colorError, token.colorPrimary],
  })
  const common = {
    xField: 'month',
    yField: 'value',
    colorField: 'type',
    // Twelve months in a narrow card: level labels, skipping the ones that would overlap.
    axis: {
      x: { labelAutoRotate: false, labelAutoHide: true },
      y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) },
    },
    tooltip: { items: [{ channel: 'y', valueFormatter: (v: number) => formatMoney(v, filter.currency) }] },
    legend: { color: { position: 'top' } },
  }
  // A column hands back its row; a line hands back the whole series, which names no single month.
  const onClick = (datum: Record<string, unknown>) => {
    const month = typeof datum.month === 'string' ? byLabel.get(datum.month) : undefined
    if (month) onSelectMonth?.(month)
  }

  function chart(view: string): ChartSpec {
    if (view === 'lines') {
      const data = months.flatMap((m) => [
        { month: label(m.month), type: income, value: m.income },
        { month: label(m.month), type: expense, value: m.expense },
        { month: label(m.month), type: net, value: m.income - m.expense },
      ])
      const values = data.map((d) => d.value)
      return {
        type: 'line',
        config: {
          ...common,
          data,
          // The library left a series off the inferred y range (spending above a negative balance), so it is given.
          scale: { color: color(true), y: { domain: [Math.min(0, ...values), Math.max(0, ...values)], nice: true } },
          point: { size: 3 },
        },
      }
    }
    return {
      type: 'column',
      onClick,
      config: {
        ...common,
        data: months.flatMap((m) => [
          { month: label(m.month), type: income, value: m.income },
          { month: label(m.month), type: expense, value: m.expense },
        ]),
        scale: { color: color(false) },
        group: true,
      },
    }
  }

  return (
    <ChartCard
      cardKey="cash-flow"
      title={t('finances.charts.cashFlow')}
      views={[
        { key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') },
        { key: 'lines', icon: <LineChartOutlined />, label: t('finances.charts.views.lines') },
      ]}
      loading={isLoading}
      error={isError}
      empty={months.every((m) => m.income === 0 && m.expense === 0)}
      emptyText={t('finances.charts.noMovement')}
      chart={chart}
    />
  )
}
