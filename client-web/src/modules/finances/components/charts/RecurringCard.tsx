import { useTranslation } from 'react-i18next'
import { Progress, Typography, theme } from 'antd'
import { PieChartOutlined, UnorderedListOutlined } from '@ant-design/icons'
import { useRecurringProgress } from '../../hooks/useAnalytics'
import { formatMoney } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'

/**
 * Card 9: how much of the month is committed to recurring purchases and how much of it was already posted.
 * An estimated amount is marked "~"; one without an amount counts as what it posted.
 */
export function RecurringCard({ currency, month }: { currency: string; month: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useRecurringProgress(currency, month)
  const money = (v: number) => formatMoney(v, currency)
  const committed = data?.committed ?? 0
  const posted = data?.posted ?? 0
  const percent = committed > 0 ? Math.round((posted / committed) * 100) : 0

  function chart(view: string): ChartSpec {
    if (view === 'donut') {
      const paid = t('finances.charts.recurringPosted')
      const left = t('finances.charts.recurringLeft')
      return {
        type: 'pie',
        config: {
          data: [
            { name: paid, value: posted },
            { name: left, value: Math.max(committed - posted, 0) },
          ],
          angleField: 'value',
          colorField: 'name',
          innerRadius: 0.6,
          label: false,
          scale: { color: { domain: [paid, left], range: [token.colorPrimary, token.colorFillSecondary] } },
          tooltip: { title: 'name', items: [{ field: 'value', name: t('finances.charts.amount'), valueFormatter: money }] },
          legend: { color: { position: 'right' } },
        },
      }
    }
    return {
      node: (
        <div className="flex h-full flex-col gap-2">
          <div className="flex items-baseline justify-between gap-2">
            <span className="tabular-nums">
              {money(posted)}{' '}
              <Typography.Text type="secondary">
                {t('finances.charts.recurringOf', { amount: money(committed) })}
              </Typography.Text>
            </span>
            <Typography.Text type="secondary" className="tabular-nums">
              {percent}%
            </Typography.Text>
          </div>
          <Progress percent={percent} showInfo={false} />
          <ul className="m-0 flex min-h-0 flex-1 list-none flex-col overflow-y-auto p-0">
            {(data?.items ?? []).map((item) => (
              <li key={item.id} className="flex items-baseline justify-between gap-3 py-0.5">
                <span className="truncate">{item.name}</span>
                <span className="shrink-0 tabular-nums">
                  <Typography.Text type={item.posted > 0 ? undefined : 'secondary'}>{money(item.posted)}</Typography.Text>
                  <Typography.Text type="secondary">
                    {' / '}
                    {item.isEstimate ? '~' : ''}
                    {money(item.expected)}
                  </Typography.Text>
                </span>
              </li>
            ))}
          </ul>
        </div>
      ),
    }
  }

  return (
    <ChartCard
      cardKey="recurring"
      title={t('finances.charts.recurring')}
      views={[
        { key: 'progress', icon: <UnorderedListOutlined />, label: t('finances.charts.views.progress') },
        { key: 'donut', icon: <PieChartOutlined />, label: t('finances.charts.views.donut') },
      ]}
      loading={isLoading}
      error={isError}
      empty={committed === 0}
      emptyText={t('finances.charts.noRecurring')}
      chart={chart}
    />
  )
}
