import { useTranslation } from 'react-i18next'
import { Typography } from 'antd'
import { OrderedListOutlined } from '@ant-design/icons'
import { useBudgets } from '../../hooks/useBudgets'
import { useCategoryNames } from '../../hooks/useCategories'
import { formatMoney } from '../../lib/format'
import { BudgetBar } from '../BudgetBar'
import { ChartCard } from './ChartCard'

/** Card 16: how each budget is going in the month, the tightest first. */
export function BudgetsCard({
  currency,
  month,
  today,
  onSelect,
}: {
  currency: string
  /** First day of the month, `YYYY-MM-DD`. */
  month: string
  today: string
  onSelect?: () => void
}) {
  const { t } = useTranslation()
  const names = useCategoryNames()
  const { data, isLoading, isError } = useBudgets(currency, month, today)
  const items = data?.items ?? []
  const money = (v: number) => formatMoney(v, currency)

  return (
    <ChartCard
      cardKey="budgets"
      title={t('finances.charts.budgets')}
      extra={
        data &&
        items.length > 0 && (
          <Typography.Text type="secondary" className="tabular-nums">
            {t('finances.budgets.spentOf', { spent: money(data.spent), amount: money(data.amount) })}
          </Typography.Text>
        )
      }
      views={[{ key: 'list', icon: <OrderedListOutlined />, label: t('finances.charts.views.list') }]}
      loading={isLoading}
      error={isError}
      empty={items.length === 0}
      emptyText={t('finances.charts.noBudgets')}
      chart={() => ({
        node: (
          <ol className="m-0 flex h-full list-none flex-col gap-3 overflow-y-auto p-0">
            {items.map((b) => (
              <li key={b.categoryId}>
                <button
                  type="button"
                  onClick={onSelect}
                  className="flex w-full cursor-pointer flex-col gap-1 border-0 bg-transparent px-1 text-left"
                  style={{ color: 'inherit' }}
                >
                  <span className="flex w-full items-baseline justify-between gap-3">
                    <span className="truncate">{names.get(b.categoryId) ?? '—'}</span>
                    <Typography.Text type="secondary" className="shrink-0 text-xs tabular-nums">
                      {t('finances.budgets.spentOf', { spent: money(b.spent), amount: money(b.amount) })}
                    </Typography.Text>
                  </span>
                  <BudgetBar budget={b} />
                </button>
              </li>
            ))}
          </ol>
        ),
      })}
    />
  )
}
