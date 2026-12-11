import { useTranslation } from 'react-i18next'
import { Typography, theme } from 'antd'
import { BarChartOutlined, OrderedListOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { usePositions } from '../../hooks/useInvestments'
import { formatDate, formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor, shortLegend } from '@/components/charts/palette'

/** Card 14: the open positions in a currency maturing in the 12 months starting in `today`'s month. Clicking one hands its id to the screen. */
export function MaturitiesCard({ currency, today, onSelect }: { currency: string; today: string; onSelect?: (positionId: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = usePositions()

  const start = dayjs(today).startOf('month')
  const months = Array.from({ length: 12 }, (_, i) => start.add(i, 'month').format('YYYY-MM'))
  const maturing = (data ?? [])
    .filter((p) => p.status === 'open' && p.currency === currency && p.maturityOn && p.maturityOn >= today && p.maturityOn.slice(0, 7) <= months[11])
    .sort((a, b) => a.maturityOn!.localeCompare(b.maturityOn!))
  const label = (p: (typeof maturing)[number]) => p.assetCode ?? p.assetName
  const names = [...new Set(maturing.map(label))]
  const money = (v: number) => formatMoney(v, currency)

  function chart(view: string): ChartSpec {
    if (view === 'list')
      return {
        node: (
          <ol className="m-0 flex h-full list-none flex-col overflow-y-auto p-0">
            {maturing.map((p) => (
              <li key={p.id}>
                <button
                  type="button"
                  onClick={() => onSelect?.(p.id)}
                  className="flex w-full cursor-pointer items-baseline justify-between gap-3 border-0 bg-transparent px-1 py-1 text-left"
                  style={{ borderBottom: `1px solid ${token.colorBorderSecondary}`, color: 'inherit' }}
                >
                  <span className="flex min-w-0 flex-col">
                    <span className="truncate">{label(p)}</span>
                    <Typography.Text type="secondary" className="text-xs">{formatDate(p.maturityOn!)}</Typography.Text>
                  </span>
                  <span className="shrink-0 tabular-nums">{money(p.currentValue)}</span>
                </button>
              </li>
            ))}
          </ol>
        ),
      }
    return {
      type: 'column',
      onClick: (datum) => typeof datum.id === 'string' && onSelect?.(datum.id),
      config: {
        data: maturing.map((p) => ({ id: p.id, month: formatMonthShort(p.maturityOn!.slice(0, 7)), name: label(p), value: p.currentValue })),
        xField: 'month',
        yField: 'value',
        colorField: 'name',
        stack: true,
        scale: { color: { domain: names, range: colorsFor(names, () => undefined, token) }, x: { domain: months.map(formatMonthShort) } },
        axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
        tooltip: { items: [{ channel: 'y', valueFormatter: money }] },
        legend: shortLegend(),
      },
    }
  }

  return (
    <ChartCard
      cardKey="maturities"
      title={t('finances.charts.maturities')}
      views={[
        { key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') },
        { key: 'list', icon: <OrderedListOutlined />, label: t('finances.charts.views.list') },
      ]}
      loading={isLoading}
      error={isError}
      empty={maturing.length === 0}
      emptyText={t('finances.charts.noMaturities')}
      chart={chart}
    />
  )
}
