import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, theme } from 'antd'
import { AppstoreOutlined, ArrowLeftOutlined, BarChartOutlined, PieChartOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { useSpendingByCategory } from '../../hooks/useAnalytics'
import { useBudgets } from '../../hooks/useBudgets'
import { useCategoryColors, useCategoryNames } from '../../hooks/useCategories'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import type { AnalyticsFilter } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor } from '@/components/charts/palette'

interface Slice {
  id: string | null
  name: string
  value: number
  hasChildren: boolean
  /** The category's budget in the month on screen, when it has one. */
  budget?: number
}

/**
 * Card 1: where the money went in a period. A category with subcategories opens into them on click; any other
 * click hands the category to the screen (Transactions filters by it).
 */
export function SpendingByCategoryCard({
  filter,
  from,
  to,
  onSelectCategory,
}: {
  filter: AnalyticsFilter
  from: string
  to: string
  onSelectCategory?: (categoryId: string | null) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const names = useCategoryNames()
  const colors = useCategoryColors()
  const [parentId, setParentId] = useState<string | undefined>()
  const { data, isLoading, isError } = useSpendingByCategory(filter, { from, to, parentId })
  // Budgets are monthly, so they show only when the period is one whole month.
  const { timeZone } = usePreferences()
  const wholeMonth = dayjs(from).date() === 1 && dayjs(from).endOf('month').format('YYYY-MM-DD') === to
  const { data: budgets } = useBudgets(filter.currency, from, todayIn(timeZone).format('YYYY-MM-DD'), wholeMonth)
  const budgetOf = new Map((wholeMonth ? (budgets?.items ?? []) : []).map((b) => [b.categoryId, b.amount]))

  const slices: Slice[] = (data ?? []).map((s) => ({
    id: s.categoryId,
    name: s.categoryId ? (names.get(s.categoryId) ?? t('finances.charts.otherCategory')) : t('finances.charts.noCategory'),
    value: s.amount,
    hasChildren: s.hasChildren,
    budget: s.categoryId ? budgetOf.get(s.categoryId) : undefined,
  }))
  const range = colorsFor(slices, (s) => (s.id ? colors.get(s.id) : undefined), token)
  const money = (v: number) => formatMoney(v, filter.currency)

  function budgetText(datum: Slice | { data?: Slice }) {
    const slice = 'name' in datum ? (datum as Slice) : (datum.data as Slice)
    if (!slice?.budget) return '—'
    return `${money(slice.budget)} · ${t('finances.charts.budgetShare', { percent: `${Math.round((slice.value / slice.budget) * 100)}%` })}`
  }

  // A treemap hands back its node, with the row under `data`; the others hand back the row itself.
  function select(datum: Record<string, unknown>) {
    const name = (datum.data as Slice | undefined)?.name ?? datum.name
    const slice = slices.find((s) => s.name === name)
    if (!slice) return
    if (slice.hasChildren && slice.id) setParentId(slice.id)
    else onSelectCategory?.(slice.id)
  }

  const common = {
    scale: { color: { domain: slices.map((s) => s.name), range } },
    tooltip: {
      title: 'name',
      items: [
        { field: 'value', name: t('finances.charts.spent'), valueFormatter: money },
        ...(budgetOf.size > 0 ? [(d: Slice | { data?: Slice }) => ({ name: t('finances.budgets.budgeted'), value: budgetText(d) })] : []),
      ],
    },
  }

  function chart(view: string): ChartSpec {
    if (view === 'bar')
      return {
        type: 'bar',
        onClick: select,
        config: {
          ...common,
          data: slices,
          xField: 'name',
          yField: 'value',
          colorField: 'name',
          legend: false,
          axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) } },
        },
      }
    if (view === 'treemap')
      return {
        type: 'treemap',
        onClick: select,
        config: {
          ...common,
          data: { name: 'root', children: slices },
          valueField: 'value',
          colorField: 'name',
          legend: false,
        },
      }
    return {
      type: 'pie',
      onClick: select,
      config: {
        ...common,
        data: slices,
        angleField: 'value',
        colorField: 'name',
        innerRadius: 0.6,
        label: false,
        legend: { color: { position: 'right', rowPadding: 4, maxRows: 8 } },
      },
    }
  }

  return (
    <ChartCard
      cardKey="spending-by-category"
      title={t('finances.charts.byCategory')}
      views={[
        { key: 'donut', icon: <PieChartOutlined />, label: t('finances.charts.views.donut') },
        { key: 'bar', icon: <BarChartOutlined />, label: t('finances.charts.views.bar') },
        { key: 'treemap', icon: <AppstoreOutlined />, label: t('finances.charts.views.treemap') },
      ]}
      extra={
        parentId && (
          <Button size="small" type="link" icon={<ArrowLeftOutlined />} onClick={() => setParentId(undefined)}>
            {names.get(parentId) ?? t('common.back')}
          </Button>
        )
      }
      loading={isLoading}
      error={isError}
      empty={slices.length === 0}
      emptyText={t('finances.charts.noSpending')}
      chart={chart}
    />
  )
}
