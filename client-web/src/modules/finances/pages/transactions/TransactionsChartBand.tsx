import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Segmented, Typography } from 'antd'
import { DownOutlined, UpOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { useChartViews, useSaveChartView } from '../../hooks/useAnalytics'
import { useAccounts } from '../../hooks/useAccounts'
import { useCards } from '../../hooks/useCards'
import { CashFlowCard } from '../../components/charts/CashFlowCard'
import { CategoryTrendCard } from '../../components/charts/CategoryTrendCard'
import { SpendingByCategoryCard } from '../../components/charts/SpendingByCategoryCard'
import { SpendingPaceCard } from '../../components/charts/SpendingPaceCard'
import type { AnalyticsFilter } from '../../models'

const BAND_KEY = 'transactions-charts'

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

/**
 * The charts above the Transactions list (cards 1–4 of the charts spec). They follow the page's period, places
 * and categories; the band can be collapsed, and stays as the user left it.
 */
export function TransactionsChartBand({ from, to, today, places, categoryIds, onSelectCategory, onSelectMonth }: Props) {
  const { t } = useTranslation()
  const { data: accounts } = useAccounts()
  const { data: cards } = useCards()
  const { data: views } = useChartViews()
  const save = useSaveChartView()

  // One currency per chart (no conversion yet); the switch only appears when there is more than one.
  const currencies = useMemo(
    () => [...new Set([...(accounts ?? []).map((a) => a.currency), ...(cards ?? []).map((c) => c.currency)])].sort(),
    [accounts, cards],
  )
  const [picked, setPicked] = useState<string>()
  const currency = picked && currencies.includes(picked) ? picked : currencies.includes('BRL') ? 'BRL' : (currencies[0] ?? 'BRL')

  const filter: AnalyticsFilter = {
    currency,
    accountIds: places.filter((p) => p.startsWith('account:')).map((p) => p.slice('account:'.length)),
    cardIds: places.filter((p) => p.startsWith('card:')).map((p) => p.slice('card:'.length)),
    categoryIds,
  }
  const collapsed = views?.find((v) => v.cardKey === BAND_KEY)?.collapsed ?? false
  const lastMonth = dayjs(to).startOf('month')

  return (
    <section className="flex shrink-0 flex-col gap-3" aria-label={t('finances.charts.title')}>
      <div className="flex flex-wrap items-center gap-2">
        <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">
          {t('finances.charts.title')}
        </Typography.Text>
        {!collapsed && currencies.length > 1 && (
          <Segmented size="small" value={currency} onChange={(c) => setPicked(c as string)} options={currencies} />
        )}
        <Button
          size="small"
          type="text"
          icon={collapsed ? <DownOutlined /> : <UpOutlined />}
          aria-expanded={!collapsed}
          onClick={() => save.mutate({ cardKey: BAND_KEY, collapsed: !collapsed })}
        >
          {collapsed ? t('finances.charts.show') : t('finances.charts.hide')}
        </Button>
      </div>
      {!collapsed && (
        // One row from lg up, so the table keeps the rest of the screen's height.
        <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">
          <SpendingByCategoryCard
            filter={filter}
            from={from}
            to={to}
            onSelectCategory={(id) => id && onSelectCategory(id)}
          />
          <CashFlowCard filter={filter} until={to} onSelectMonth={(m) => onSelectMonth(dayjs(`${m}-01`))} />
          <SpendingPaceCard filter={filter} month={lastMonth} today={today} />
          {categoryIds.length === 1 && <CategoryTrendCard filter={{ ...filter, categoryIds: [] }} categoryId={categoryIds[0]} until={to} />}
        </div>
      )}
    </section>
  )
}
