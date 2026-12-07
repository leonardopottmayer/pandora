import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { AreaChartOutlined, LineChartOutlined } from '@ant-design/icons'
import { useAccountBalancesOverTime } from '../../hooks/useAnalytics'
import { useAccounts } from '../../hooks/useAccounts'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor, shortLegend } from '@/components/charts/palette'

/** Card 7: each account's balance at the end of each of the 12 months ending in `until`'s month. */
export function AccountBalancesCard({ currency, until }: { currency: string; until: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data: accounts } = useAccounts({ includeArchived: true })
  const { data, isLoading, isError } = useAccountBalancesOverTime(currency, until)

  const byId = new Map((accounts ?? []).map((a) => [a.id, a]))
  const series = (data?.accounts ?? []).map((s) => ({ ...s, name: byId.get(s.accountId)?.name ?? '—' }))
  const months = (data?.months ?? []).map(formatMonthShort)
  const range = colorsFor(series, (s) => byId.get(s.accountId)?.color ?? undefined, token)
  const money = (v: number) => formatMoney(v, currency)
  const common = {
    xField: 'month',
    yField: 'value',
    axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
    tooltip: { items: [{ channel: 'y', valueFormatter: money }] },
    legend: shortLegend(),
  }

  function chart(view: string): ChartSpec {
    if (view === 'total') {
      const total = months.map((month, i) => ({ month, value: series.reduce((sum, s) => sum + s.balances[i], 0) }))
      return { type: 'line', config: { ...common, data: total, style: { stroke: token.colorPrimary }, point: { size: 3 } } }
    }
    return {
      type: 'area',
      config: {
        ...common,
        data: series.flatMap((s) => s.balances.map((value, i) => ({ month: months[i], account: s.name, value }))),
        colorField: 'account',
        stack: true,
        scale: { color: { domain: series.map((s) => s.name), range } },
        style: { fillOpacity: 0.6 },
      },
    }
  }

  return (
    <ChartCard
      cardKey="account-balances"
      title={t('finances.charts.balances')}
      views={[
        { key: 'stacked', icon: <AreaChartOutlined />, label: t('finances.charts.views.stacked') },
        { key: 'total', icon: <LineChartOutlined />, label: t('finances.charts.views.total') },
      ]}
      loading={isLoading}
      error={isError}
      empty={series.every((s) => s.balances.every((b) => b === 0))}
      emptyText={t('finances.charts.noBalances')}
      chart={chart}
    />
  )
}
