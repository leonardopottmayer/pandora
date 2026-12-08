import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { BarChartOutlined, LineChartOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { useStatementTotals } from '../../hooks/useAnalytics'
import { useCards } from '../../hooks/useCards'
import { formatMoney, formatMoneyCompact, formatMonthShort } from '../../lib/format'
import { ChartCard, type ChartSpec } from './ChartCard'
import { colorsFor, shortLegend } from '@/components/charts/palette'

/**
 * Card 8: each card's statement total per reference month, for the 12 months ending in `until`'s month. A statement
 * still open is drawn lighter: its total can still grow. Clicking a statement hands its id to the screen.
 */
export function StatementsCard({ currency, until, onSelect }: { currency: string; until: string; onSelect?: (statementId: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data: cards } = useCards({ includeArchived: true })
  const { data, isLoading, isError } = useStatementTotals(currency, until)

  const names = new Map((cards ?? []).map((c) => [c.id, c.name]))
  const statements = data ?? []
  const cardIds = [...new Set(statements.map((s) => s.cardId))]
  const range = colorsFor(cardIds, () => undefined, token)
  // Every month shows, even one without statements, so the axis is the same 12 months as the other cards.
  const months = Array.from({ length: 12 }, (_, i) => dayjs(until).startOf('month').subtract(11 - i, 'month').format('YYYY-MM'))
  const points = months.flatMap((month) =>
    statements
      .filter((s) => s.referenceMonth === month)
      .map((s) => ({ id: s.statementId, month: formatMonthShort(month), card: names.get(s.cardId) ?? '—', value: s.amount, open: s.status === 'open' })),
  )
  const money = (v: number) => formatMoney(v, currency)
  const common = {
    data: points,
    xField: 'month',
    yField: 'value',
    colorField: 'card',
    scale: { color: { domain: cardIds.map((id) => names.get(id) ?? '—'), range }, x: { domain: months.map(formatMonthShort) } },
    axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, currency) } },
    tooltip: { items: [{ channel: 'y', valueFormatter: money }] },
    legend: shortLegend(),
  }
  const select = (datum: Record<string, unknown>) => typeof datum.id === 'string' && onSelect?.(datum.id)

  function chart(view: string): ChartSpec {
    if (view === 'lines') return { type: 'line', config: { ...common, point: { size: 3 } } }
    return {
      type: 'column',
      onClick: select,
      config: { ...common, stack: true, style: { fillOpacity: (d: { open: boolean }) => (d.open ? 0.45 : 1) } },
    }
  }

  return (
    <ChartCard
      cardKey="statements"
      title={t('finances.charts.statements')}
      views={[
        { key: 'columns', icon: <BarChartOutlined />, label: t('finances.charts.views.columns') },
        { key: 'lines', icon: <LineChartOutlined />, label: t('finances.charts.views.lines') },
      ]}
      loading={isLoading}
      error={isError}
      empty={points.length === 0}
      emptyText={t('finances.charts.noStatements')}
      chart={chart}
    />
  )
}
