import dayjs, { type Dayjs } from 'dayjs'
import { ChartBand } from '../../components/charts/ChartBand'
import { CashFlowCard } from '../../components/charts/CashFlowCard'
import { CategoryTrendCard } from '../../components/charts/CategoryTrendCard'
import { SpendingByCategoryCard } from '../../components/charts/SpendingByCategoryCard'
import { SpendingPaceCard } from '../../components/charts/SpendingPaceCard'
import type { AnalyticsFilter } from '../../models'

interface Props {
  /** The page's period: first and last day (`YYYY-MM-DD`). */
  from: string
  to: string
  today: Dayjs
  /** The page's place filter, as `account:<id>` / `card:<id>`. */
  places: string[]
  categoryIds: string[]
  onSelectCategory: (categoryId: string) => void
  onSelectMonth: (month: Dayjs) => void
}

/** The charts above the Transactions list (cards 1–4 of the charts spec). They follow the page's period, places and categories. */
export function TransactionsChartBand({ from, to, today, places, categoryIds, onSelectCategory, onSelectMonth }: Props) {
  const lastMonth = dayjs(to).startOf('month')
  const filter = (currency: string): AnalyticsFilter => ({
    currency,
    accountIds: places.filter((p) => p.startsWith('account:')).map((p) => p.slice('account:'.length)),
    cardIds: places.filter((p) => p.startsWith('card:')).map((p) => p.slice('card:'.length)),
    categoryIds,
  })

  return (
    <ChartBand bandKey="transactions-charts">
      {(currency) => (
        <>
          <SpendingByCategoryCard filter={filter(currency)} from={from} to={to} onSelectCategory={(id) => id && onSelectCategory(id)} />
          <CashFlowCard filter={filter(currency)} until={to} onSelectMonth={(m) => onSelectMonth(dayjs(`${m}-01`))} />
          <SpendingPaceCard filter={filter(currency)} month={lastMonth} today={today} />
          {categoryIds.length === 1 && (
            <CategoryTrendCard filter={{ ...filter(currency), categoryIds: [] }} categoryId={categoryIds[0]} until={to} />
          )}
        </>
      )}
    </ChartBand>
  )
}
