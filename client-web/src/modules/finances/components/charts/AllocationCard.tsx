import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Segmented, theme } from 'antd'
import { AppstoreOutlined, BarChartOutlined, PieChartOutlined } from '@ant-design/icons'
import { useAccountNames } from '../../hooks/useAccounts'
import { useAssetClassMap, usePositions } from '../../hooks/useInvestments'
import { assetClassLabel } from '../../lib/investments'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import type { PositionDto } from '../../models'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor } from '@/components/charts/palette'

type Grouping = 'class' | 'account' | 'index'

/** Card 10: how the open positions in a currency split, by class, by institution (account) or by index. */
export function AllocationCard({ currency, onSelect }: { currency: string; onSelect?: () => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [grouping, setGrouping] = useState<Grouping>('class')
  const { data, isLoading, isError } = usePositions()
  const classes = useAssetClassMap()
  const accountNames = useAccountNames()

  const name: Record<Grouping, (p: PositionDto) => string> = {
    class: (p) => assetClassLabel(classes.get(p.assetClassId), t),
    account: (p) => accountNames.get(p.accountId) ?? '—',
    index: (p) => (p.index ? t(`finances.investments.indexes.${p.index}`) : t('finances.charts.noIndex')),
  }
  const totals = new Map<string, number>()
  for (const p of data ?? []) {
    if (p.status !== 'open' || p.currency !== currency) continue
    const key = name[grouping](p)
    totals.set(key, (totals.get(key) ?? 0) + p.currentValue)
  }
  const slices = [...totals].map(([key, value]) => ({ name: key, value })).sort((a, b) => b.value - a.value)
  const range = colorsFor(slices, () => undefined, token)
  const money = (v: number) => formatMoney(v, currency)
  const common = {
    data: slices,
    colorField: 'name',
    scale: { color: { domain: slices.map((s) => s.name), range } },
    tooltip: { title: 'name', items: [{ field: 'value', name: t('finances.charts.amount'), valueFormatter: money }] },
  }
  const select = () => onSelect?.()

  function chart(view: string): ChartSpec {
    if (view === 'treemap')
      return { type: 'treemap', onClick: select, config: { ...common, data: { name: 'root', children: slices }, valueField: 'value', legend: false } }
    if (view === 'bar')
      return {
        type: 'bar',
        onClick: select,
        config: {
          ...common,
          xField: 'name',
          yField: 'value',
          legend: false,
          axis: { y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
        },
      }
    return {
      type: 'pie',
      onClick: select,
      config: { ...common, angleField: 'value', innerRadius: 0.6, label: false, legend: { color: { position: 'right', maxRows: 8 } } },
    }
  }

  return (
    <ChartCard
      cardKey="allocation"
      title={t('finances.charts.allocation')}
      views={[
        { key: 'donut', icon: <PieChartOutlined />, label: t('finances.charts.views.donut') },
        { key: 'treemap', icon: <AppstoreOutlined />, label: t('finances.charts.views.treemap') },
        { key: 'bar', icon: <BarChartOutlined />, label: t('finances.charts.views.bar') },
      ]}
      extra={
        <Segmented
          size="small"
          value={grouping}
          onChange={(v) => setGrouping(v as Grouping)}
          options={(['class', 'account', 'index'] as const).map((g) => ({ value: g, label: t(`finances.charts.allocationBy.${g}`) }))}
        />
      }
      loading={isLoading}
      error={isError}
      empty={slices.length === 0}
      emptyText={t('finances.charts.noInvestments')}
      chart={chart}
    />
  )
}
