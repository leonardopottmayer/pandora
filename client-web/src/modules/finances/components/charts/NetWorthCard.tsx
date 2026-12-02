import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { AreaChartOutlined, LineChartOutlined } from '@ant-design/icons'
import { useNetWorth } from '../../hooks/useAnalytics'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'

/** Card 11: what the accounts and the investments added up to at the end of each of the 12 months ending in `until`'s month. */
export function NetWorthCard({ currency, until }: { currency: string; until: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useNetWorth(currency, until)
  const months = data ?? []
  const accounts = t('finances.charts.accounts')
  const investments = t('finances.charts.investments')
  const common = {
    xField: 'month',
    yField: 'value',
    axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
    tooltip: { items: [{ channel: 'y', valueFormatter: (v: number) => formatMoney(v, currency) }] },
  }

  function chart(view: string): ChartSpec {
    if (view === 'total')
      return {
        type: 'line',
        config: {
          ...common,
          data: months.map((m) => ({ month: formatMonthShort(m.month), value: m.accounts + m.investments })),
          style: { stroke: token.colorPrimary },
          point: { size: 3 },
        },
      }
    return {
      type: 'area',
      config: {
        ...common,
        data: months.flatMap((m) => [
          { month: formatMonthShort(m.month), type: accounts, value: m.accounts },
          { month: formatMonthShort(m.month), type: investments, value: m.investments },
        ]),
        colorField: 'type',
        stack: true,
        scale: { color: { domain: [accounts, investments], range: [token.blue, token.purple] } },
        style: { fillOpacity: 0.6 },
        legend: { color: { position: 'top' } },
      },
    }
  }

  return (
    <ChartCard
      cardKey="net-worth"
      title={t('finances.charts.netWorth')}
      views={[
        { key: 'stacked', icon: <AreaChartOutlined />, label: t('finances.charts.views.stacked') },
        { key: 'total', icon: <LineChartOutlined />, label: t('finances.charts.views.total') },
      ]}
      loading={isLoading}
      error={isError}
      empty={months.every((m) => m.accounts === 0 && m.investments === 0)}
      emptyText={t('finances.charts.noBalances')}
      chart={chart}
    />
  )
}
