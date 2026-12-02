import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { BarChartOutlined, LineChartOutlined } from '@ant-design/icons'
import { useInvestmentFlows } from '../../hooks/useAnalytics'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'

/**
 * Card 12: what went into the portfolio (up) and came out of it (down) in each of the 12 months ending in `until`'s
 * month. Card 13 (`income`) draws the income received from the same numbers.
 */
export function InvestmentFlowsCard({ currency, until, income = false }: { currency: string; until: string; income?: boolean }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useInvestmentFlows(currency, until)
  const months = data ?? []
  const money = (v: number) => formatMoney(v, currency)
  const common = {
    xField: 'month',
    yField: 'value',
    axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
    tooltip: { items: [{ channel: 'y', valueFormatter: money }] },
  }

  function chart(view: string): ChartSpec {
    if (income) {
      const data = months.map((m) => ({ month: formatMonthShort(m.month), value: m.income }))
      return view === 'lines'
        ? { type: 'line', config: { ...common, data, style: { stroke: token.colorSuccess }, point: { size: 3 } } }
        : { type: 'column', config: { ...common, data, style: { fill: token.colorSuccess } } }
    }
    const contributed = t('finances.charts.contributed')
    const redeemed = t('finances.charts.redeemed')
    return {
      type: 'column',
      config: {
        ...common,
        // Money leaving the portfolio is drawn below zero, so a month with both reads at a glance.
        data: months.flatMap((m) => [
          { month: formatMonthShort(m.month), type: contributed, value: m.contributed },
          { month: formatMonthShort(m.month), type: redeemed, value: -m.redeemed },
        ]),
        colorField: 'type',
        stack: true,
        scale: { color: { domain: [contributed, redeemed], range: [token.colorPrimary, token.colorWarning] } },
        tooltip: { items: [{ channel: 'y', valueFormatter: (v: number) => money(Math.abs(v)) }] },
        legend: { color: { position: 'top' } },
      },
    }
  }

  return (
    <ChartCard
      cardKey={income ? 'investment-income' : 'investment-flows'}
      title={t(income ? 'finances.charts.investmentIncome' : 'finances.charts.investmentFlows')}
      views={
        income
          ? [
              { key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') },
              { key: 'lines', icon: <LineChartOutlined />, label: t('finances.charts.views.lines') },
            ]
          : [{ key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') }]
      }
      loading={isLoading}
      error={isError}
      empty={months.every((m) => (income ? m.income === 0 : m.contributed === 0 && m.redeemed === 0))}
      emptyText={t(income ? 'finances.charts.noIncome' : 'finances.charts.noInvestmentFlows')}
      chart={chart}
    />
  )
}
