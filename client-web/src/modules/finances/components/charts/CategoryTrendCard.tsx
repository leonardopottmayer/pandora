import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { BarChartOutlined, LineChartOutlined } from '@ant-design/icons'
import { useCategoryTrend } from '../../hooks/useAnalytics'
import { useCategoryNames } from '../../hooks/useCategories'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import type { AnalyticsFilter } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'

/** Card 3: one category's spending (subcategories included) in the 12 months ending in `until`'s month, with its average. */
export function CategoryTrendCard({ filter, categoryId, until }: { filter: AnalyticsFilter; categoryId: string; until: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const names = useCategoryNames()
  const { data, isLoading, isError } = useCategoryTrend(filter, categoryId, until)

  const points = (data?.months ?? []).map((m) => ({ month: formatMonthShort(m.month), value: m.amount }))
  const average = data?.average ?? 0
  const money = (v: number) => formatMoney(v, filter.currency)

  const common = {
    data: points,
    xField: 'month',
    yField: 'value',
    axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) } },
    tooltip: { items: [{ channel: 'y', name: t('finances.charts.spent'), valueFormatter: money }] },
    // The average as a dashed rule across the chart, so a month above it stands out.
    annotations: [
      {
        type: 'lineY',
        data: [average],
        style: { stroke: token.colorTextTertiary, lineDash: [4, 4] },
        label: { text: `${t('finances.charts.average')} ${money(average)}`, position: 'left', dy: -6, style: { fill: token.colorTextTertiary } },
      },
    ],
  }

  function chart(view: string): ChartSpec {
    if (view === 'columns')
      return { type: 'column', config: { ...common, style: { fill: token.colorPrimary } } }
    return { type: 'line', config: { ...common, style: { stroke: token.colorPrimary }, point: { size: 3 } } }
  }

  return (
    <ChartCard
      cardKey="category-trend"
      title={t('finances.charts.categoryTrend', { category: names.get(categoryId) ?? '' })}
      views={[
        { key: 'line', icon: <LineChartOutlined />, label: t('finances.charts.views.line') },
        { key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') },
      ]}
      loading={isLoading}
      error={isError}
      empty={points.every((p) => p.value === 0)}
      emptyText={t('finances.charts.noSpending')}
      chart={chart}
    />
  )
}
