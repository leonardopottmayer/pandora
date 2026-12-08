import { Suspense, lazy, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Empty, Segmented, Skeleton, Typography, theme } from 'antd'
import { useChartViews, useSaveChartView } from '../../hooks/useAnalytics'
import type { PlotClick, PlotType } from '@/components/charts/Plot'

const Plot = lazy(() => import('@/components/charts/Plot'))

/** One way of drawing a card's data: the icon in the switcher and what it draws. */
export interface ChartViewOption {
  key: string
  icon: ReactNode
  label: string
}

/** The chart drawn for the chosen view, or plain content for a view that is not a chart (a list, a progress bar). */
export type ChartSpec =
  | {
      type: PlotType
      config: Record<string, unknown>
      /** Called with the clicked datum (a row of `config.data`). */
      onClick?: PlotClick
    }
  | { node: ReactNode }

interface ChartCardProps {
  /** Stable key the chosen view is saved under (fin027), e.g. `spending-by-category`. */
  cardKey: string
  title: string
  /** The first one is the default. */
  views: ChartViewOption[]
  /** Something next to the title, like the way back from a subcategory. */
  extra?: ReactNode
  loading: boolean
  error: boolean
  empty: boolean
  emptyText: string
  chart: (view: string) => ChartSpec
}

/**
 * A titled chart in a bordered panel, with a switcher for how it is drawn. The view the user picks is saved
 * per user; a saved view the card no longer offers falls back to the first.
 */
export function ChartCard({ cardKey, title, views, extra, loading, error, empty, emptyText, chart }: ChartCardProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data: saved } = useChartViews()
  const save = useSaveChartView()

  const savedView = saved?.find((v) => v.cardKey === cardKey)?.view
  const view = views.some((v) => v.key === savedView) ? savedView! : views[0].key

  let body: ReactNode
  if (loading) body = <Skeleton active paragraph={{ rows: 4 }} />
  else if (error) body = <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('finances.charts.loadError')} />
  else if (empty) body = <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={emptyText} />
  else {
    const spec = chart(view)
    body = 'node' in spec ? spec.node : (
      <Suspense fallback={<Skeleton active paragraph={{ rows: 4 }} />}>
        {/* The library loses the clicked datum after updating a chart in place, so new data draws a new one. */}
        <Plot key={`${spec.type}:${JSON.stringify(spec.config.data)}`} type={spec.type} config={spec.config} onClick={spec.onClick} />
      </Suspense>
    )
  }

  return (
    <section
      aria-label={title}
      className="flex min-w-0 flex-col gap-2 rounded-xl px-4 py-3"
      style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
    >
      <div className="flex items-center justify-between gap-2">
        {/* Wraps instead of squeezing the title when something sits next to it (the allocation's grouping). */}
        <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
          <Typography.Text strong className="truncate">
            {title}
          </Typography.Text>
          {extra}
        </div>
        {views.length > 1 && (
          <Segmented
            size="small"
            value={view}
            onChange={(next) => save.mutate({ cardKey, view: next as string })}
            options={views.map((v) => ({ value: v.key, icon: v.icon, title: v.label }))}
          />
        )}
      </div>
      <div className="h-44 min-w-0">{body}</div>
    </section>
  )
}
