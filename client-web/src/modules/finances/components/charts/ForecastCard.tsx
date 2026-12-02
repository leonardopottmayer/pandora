import { useTranslation } from 'react-i18next'
import { Typography, theme } from 'antd'
import { LineChartOutlined, OrderedListOutlined } from '@ant-design/icons'
import { useMonthForecast } from '../../hooks/useAnalytics'
import { formatDate, formatMoney, formatMoneyCompact } from '../../lib/format'
import type { ForecastItemDto } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'

/**
 * Card 15: where the accounts close the month — realized day by day up to today, projected after it from what is
 * scheduled, the account recurrences still to come and the statements to pay. Only the current month is projected.
 */
export function ForecastCard({
  currency,
  month,
  today,
  onSelect,
}: {
  currency: string
  /** First day of the month, `YYYY-MM-DD`. */
  month: string
  today: string
  onSelect?: (item: ForecastItemDto) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useMonthForecast(currency, month, today)
  const days = data?.days ?? []
  const items = data?.items ?? []
  const money = (v: number) => formatMoney(v, currency)
  const realized = t('finances.charts.realized')
  const projected = t('finances.charts.projected')

  function chart(view: string): ChartSpec {
    if (view === 'list')
      return {
        node: (
          <div className="flex h-full flex-col">
            <ol className="m-0 flex min-h-0 flex-1 list-none flex-col overflow-y-auto p-0">
              {items.map((item, i) => (
                <li key={`${item.source}-${item.id}-${i}`}>
                  <button
                    type="button"
                    onClick={() => onSelect?.(item)}
                    className="flex w-full cursor-pointer items-baseline justify-between gap-3 border-0 bg-transparent px-1 py-1 text-left"
                    style={{ borderBottom: `1px solid ${token.colorBorderSecondary}`, color: 'inherit' }}
                  >
                    <span className="flex min-w-0 flex-col">
                      <span className="truncate">{item.name || '—'}</span>
                      <Typography.Text type="secondary" className="truncate text-xs">
                        {`${formatDate(item.date)} · ${t(`finances.charts.forecastSource.${item.source}`)}`}
                      </Typography.Text>
                    </span>
                    {item.amount === null ? (
                      <Typography.Text type="secondary" className="shrink-0 text-xs">{t('finances.charts.amountUnknown')}</Typography.Text>
                    ) : (
                      <span className="shrink-0 tabular-nums" style={{ color: item.amount < 0 ? token.colorError : token.colorSuccess }}>
                        {`${item.isEstimate ? '~' : ''}${money(item.amount)}`}
                      </span>
                    )}
                  </button>
                </li>
              ))}
            </ol>
            <div className="flex justify-between gap-3 px-1 pt-1.5">
              <Typography.Text type="secondary">{t('finances.charts.forecastEnd')}</Typography.Text>
              <span className="font-semibold tabular-nums">{money(data?.end ?? 0)}</span>
            </div>
          </div>
        ),
      }
    // Today has both values, so the dashed projection starts where the realized line ends.
    const points = days.flatMap((d) => [
      ...(d.realized === null ? [] : [{ day: Number(d.day.slice(8)), type: realized, value: d.realized }]),
      ...(d.projected === null ? [] : [{ day: Number(d.day.slice(8)), type: projected, value: d.projected }]),
    ])
    const values = points.map((p) => p.value)
    return {
      type: 'line',
      config: {
        data: points,
        xField: 'day',
        yField: 'value',
        colorField: 'type',
        scale: {
          color: { domain: [realized, projected], range: [token.colorPrimary, token.colorPrimary] },
          y: { domain: [Math.min(0, ...values), Math.max(0, ...values)], nice: true },
        },
        style: { lineDash: (data: { type: string }[]) => (data[0]?.type === projected ? [4, 4] : undefined) },
        axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
        tooltip: { items: [{ channel: 'y', valueFormatter: money }] },
        legend: { color: { position: 'top' } },
      },
    }
  }

  return (
    <ChartCard
      cardKey="forecast"
      title={t('finances.charts.forecast')}
      extra={
        items.length > 0 && (
          <Typography.Text type="secondary" className="tabular-nums">
            {money(data!.end)}
          </Typography.Text>
        )
      }
      views={[
        { key: 'line', icon: <LineChartOutlined />, label: t('finances.charts.views.line') },
        { key: 'list', icon: <OrderedListOutlined />, label: t('finances.charts.views.list') },
      ]}
      loading={isLoading}
      error={isError}
      empty={days.length === 0}
      emptyText={t('finances.charts.noForecast')}
      chart={chart}
    />
  )
}
