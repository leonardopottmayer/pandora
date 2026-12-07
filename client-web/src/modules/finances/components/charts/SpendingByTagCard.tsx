import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { BarChartOutlined, PieChartOutlined } from '@ant-design/icons'
import { useSpendingByTag } from '../../hooks/useAnalytics'
import { useTags } from '../../hooks/useTags'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import type { AnalyticsFilter } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor } from '@/components/charts/palette'

/**
 * Card 6: what was spent on each tag in a period. A purchase with two tags counts in both, so the tags do not add
 * up to the month's spending. Clicking a tag hands it to the screen.
 */
export function SpendingByTagCard({
  filter,
  from,
  to,
  onSelectTag,
}: {
  filter: Pick<AnalyticsFilter, 'currency' | 'accountIds' | 'cardIds'>
  from: string
  to: string
  onSelectTag?: (tagId: string) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data: tags } = useTags()
  const { data, isLoading, isError } = useSpendingByTag(filter, { from, to })

  const byId = new Map((tags ?? []).map((tag) => [tag.id, tag]))
  const slices = (data ?? []).map((s) => ({ id: s.tagId, name: byId.get(s.tagId)?.name ?? '—', value: s.amount }))
  const range = colorsFor(slices, (s) => byId.get(s.id)?.color ?? undefined, token)
  const money = (v: number) => formatMoney(v, filter.currency)
  const select = (datum: Record<string, unknown>) => {
    const id = (datum.data as { id?: string } | undefined)?.id ?? datum.id
    if (typeof id === 'string') onSelectTag?.(id)
  }
  const common = {
    data: slices,
    colorField: 'name',
    scale: { color: { domain: slices.map((s) => s.name), range } },
    tooltip: { title: 'name', items: [{ field: 'value', name: t('finances.charts.spent'), valueFormatter: money }] },
  }

  function chart(view: string): ChartSpec {
    if (view === 'donut')
      return {
        type: 'pie',
        onClick: select,
        config: { ...common, angleField: 'value', innerRadius: 0.6, label: false, legend: { color: { position: 'right', maxRows: 8 } } },
      }
    return {
      type: 'bar',
      onClick: select,
      config: {
        ...common,
        xField: 'name',
        yField: 'value',
        legend: false,
        axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, filter.currency) } },
      },
    }
  }

  return (
    <ChartCard
      cardKey="spending-by-tag"
      title={t('finances.charts.byTag')}
      views={[
        { key: 'bar', icon: <BarChartOutlined />, label: t('finances.charts.views.bar') },
        { key: 'donut', icon: <PieChartOutlined />, label: t('finances.charts.views.donut') },
      ]}
      loading={isLoading}
      error={isError}
      empty={slices.length === 0}
      emptyText={t('finances.charts.noTagSpending')}
      chart={chart}
    />
  )
}
