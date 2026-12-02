import { useTranslation } from 'react-i18next'
import { Typography, theme } from 'antd'
import { BarChartOutlined, OrderedListOutlined } from '@ant-design/icons'
import { useTopExpenses } from '../../hooks/useAnalytics'
import { useAccountNames } from '../../hooks/useAccounts'
import { useCardNames } from '../../hooks/useCards'
import { formatDate, formatMoney, formatMoneyCompact } from '../../lib/format'
import type { AnalyticsFilter, TopExpenseDto } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'

/** Card 5: the period's ten largest purchases. Clicking one hands its id to the screen. */
export function TopExpensesCard({
  filter,
  from,
  to,
  onSelect,
}: {
  filter: Pick<AnalyticsFilter, 'currency' | 'accountIds' | 'cardIds'>
  from: string
  to: string
  onSelect?: (transactionId: string) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const accountNames = useAccountNames()
  const cardNames = useCardNames()
  const { data, isLoading, isError } = useTopExpenses(filter, { from, to })
  const expenses = data ?? []
  const money = (v: number) => formatMoney(v, filter.currency)
  const place = (e: TopExpenseDto) => (e.cardId ? cardNames.get(e.cardId) : e.accountId ? accountNames.get(e.accountId) : undefined)

  function chart(view: string): ChartSpec {
    if (view === 'bar')
      return {
        type: 'bar',
        onClick: (datum) => typeof datum.id === 'string' && onSelect?.(datum.id),
        config: {
          // A purchase's name repeats (two "Mercado"s), so the axis keys on its position.
          data: expenses.map((e, i) => ({ id: e.id, key: `${i + 1}. ${e.description}`, value: e.amount })),
          xField: 'key',
          yField: 'value',
          style: { fill: token.colorError },
          axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) } },
          tooltip: { items: [{ channel: 'y', name: t('finances.charts.spent'), valueFormatter: money }] },
        },
      }
    return {
      node: (
        <ol className="m-0 flex h-full list-none flex-col overflow-y-auto p-0">
          {expenses.map((e) => (
            <li key={e.id}>
              <button
                type="button"
                onClick={() => onSelect?.(e.id)}
                className="flex w-full cursor-pointer items-baseline justify-between gap-3 border-0 bg-transparent px-1 py-1 text-left"
                style={{ borderBottom: `1px solid ${token.colorBorderSecondary}`, color: 'inherit' }}
              >
                <span className="flex min-w-0 flex-col">
                  <span className="truncate">{e.description}</span>
                  <Typography.Text type="secondary" className="truncate text-xs">
                    {[formatDate(e.occurredOn), place(e)].filter(Boolean).join(' · ')}
                  </Typography.Text>
                </span>
                <span className="shrink-0 tabular-nums">{money(e.amount)}</span>
              </button>
            </li>
          ))}
        </ol>
      ),
    }
  }

  return (
    <ChartCard
      cardKey="top-expenses"
      title={t('finances.charts.topExpenses')}
      views={[
        { key: 'list', icon: <OrderedListOutlined />, label: t('finances.charts.views.list') },
        { key: 'bar', icon: <BarChartOutlined />, label: t('finances.charts.views.bar') },
      ]}
      loading={isLoading}
      error={isError}
      empty={expenses.length === 0}
      emptyText={t('finances.charts.noSpending')}
      chart={chart}
    />
  )
}
