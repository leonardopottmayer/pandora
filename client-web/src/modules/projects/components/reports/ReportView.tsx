import { Suspense, lazy, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Empty, Skeleton, Statistic, Table, Typography, theme } from 'antd'
import dayjs from 'dayjs'
import { chartPalette } from '@/components/charts/palette'
import type { PlotType } from '@/components/charts/Plot'
import { toErrorMessage } from '@/lib/api/envelope'
import type {
  BurndownDto,
  FlowDto,
  LeadCycleDto,
  QueryChartDto,
  QueryResultDto,
  SavedQueryDto,
  TrendDto,
  VelocityDto,
} from '../../models'
import { useReport } from '../../hooks/useReports'
import {
  FLOW_CATEGORIES,
  burndownSeries,
  flowSeries,
  isIncomplete,
  pivotTable,
  trendSeries,
  velocitySeries,
  type ReportSpec,
} from '../../lib/reports'

const Plot = lazy(() => import('@/components/charts/Plot'))

interface ReportViewProps {
  projectKey: string
  spec: ReportSpec
  saved: SavedQueryDto[]
  /** Opens an item (a row of a list, a point of lead time). */
  onOpen?: (itemKey: string) => void
}

/** Draws one report from its spec: the chart, a number or a table, with its own loading, error and empty states. */
export function ReportView({ projectKey, spec, saved, onOpen }: ReportViewProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const report = useReport<unknown>(projectKey, spec, saved)
  const palette = chartPalette(token)

  const empty = (text: string) => (
    <div className="flex h-full items-center justify-center">
      <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={text} />
    </div>
  )
  if (isIncomplete(spec)) return empty(t('projects.reports.incomplete'))
  if (spec.kind === 'query-count' || spec.kind === 'query-list') {
    const query = saved.find((q) => q.id === spec.config.savedQueryId)
    if (!query) return empty(t('projects.reports.queryGone'))
  }
  if (report.isLoading) return <Skeleton active paragraph={{ rows: 4 }} />
  if (report.isError) return empty(toErrorMessage(report.error, t('projects.reports.loadError')))

  const s = (name: string) => t(`projects.reports.series.${name}`)
  const names = (list: string[]) => Object.fromEntries(list.map((n) => [n, s(n)]))
  const chart = (type: PlotType, config: Record<string, unknown>, note?: ReactNode) => (
    <div className="flex h-full min-h-0 flex-col">
      {note && <Typography.Text type="secondary" className="shrink-0 text-xs">{note}</Typography.Text>}
      <div className="min-h-0 flex-1">
        <Suspense fallback={<Skeleton active paragraph={{ rows: 4 }} />}>
          <Plot key={JSON.stringify(config.data)} type={type} config={{ legend: { color: { position: 'top' } }, ...config }} />
        </Suspense>
      </div>
    </div>
  )
  const lines = (data: unknown[], domain: string[], range: string[]) =>
    ({ data, xField: 'x', yField: 'value', colorField: 'series', scale: { color: { domain, range } } })

  switch (spec.kind) {
    case 'burndown':
    case 'burnup': {
      const data = report.data as BurndownDto
      const up = spec.kind === 'burnup'
      const series = up ? ['completed', 'scope'] : ['remaining', 'ideal']
      const range = up ? [token.colorSuccess, token.colorPrimary] : [token.colorPrimary, token.colorTextQuaternary]
      if (data.days.length === 0) return empty(t('projects.reports.noData'))
      if (data.days.every((d) => d.scope === null)) return empty(t('projects.reports.notStarted'))
      return chart('line', { ...lines(burndownSeries(data, up, names(series)), series.map(s), range), point: { shapeField: 'point', sizeField: 2 } })
    }
    case 'velocity': {
      const data = report.data as VelocityDto
      if (data.sprints.length === 0) return empty(t('projects.reports.noClosedSprints'))
      return chart(
        'column',
        { ...lines(velocitySeries(data, names(['committed', 'completed'])), [s('committed'), s('completed')], [token.colorTextQuaternary, token.colorPrimary]), group: true },
        t('projects.reports.average', { value: data.average }),
      )
    }
    case 'cumulative-flow':
      return flow(report.data as FlowDto)
    case 'lead-cycle': {
      const data = report.data as LeadCycleDto
      if (data.items.length === 0) return empty(t('projects.reports.noCompleted'))
      const points = data.items.flatMap((i) => [
        { x: dayjs(i.completedOn).format('DD/MM'), series: s('lead'), value: i.leadDays, key: i.key },
        ...(i.cycleDays === null ? [] : [{ x: dayjs(i.completedOn).format('DD/MM'), series: s('cycle'), value: i.cycleDays, key: i.key }]),
      ])
      const note = [
        data.lead && t('projects.reports.percentiles', { name: s('lead'), ...data.lead }),
        data.cycle && t('projects.reports.percentiles', { name: s('cycle'), ...data.cycle }),
      ].filter(Boolean).join(' · ')
      return chart('scatter', { ...lines(points, [s('lead'), s('cycle')], [token.colorPrimary, token.colorWarning]), shapeField: 'point', tooltip: { title: 'key' } }, note)
    }
    case 'trend': {
      const data = report.data as TrendDto
      const series = ['opened', 'closed', 'open']
      return chart('line', { ...lines(trendSeries(data, names(series)), series.map(s), [token.colorError, token.colorSuccess, token.colorTextTertiary]), point: { shapeField: 'point', sizeField: 2 } })
    }
    case 'query-chart': {
      const data = report.data as QueryChartDto
      if (data.chart === 'trend') return flow(data.flow!)
      if (data.series.length === 0) return empty(t('projects.reports.noData'))
      const label = (v: string | null) => v ?? t('projects.reports.emptyGroup')
      if (data.chart === 'pivot') {
        const pivot = pivotTable(data.series, t('projects.reports.emptyGroup'))
        return (
          <Table
            size="small"
            pagination={false}
            scroll={{ x: true }}
            rowKey="group"
            dataSource={pivot.rows}
            columns={[
              { title: t(`projects.fields.${data.groupBy}`, { defaultValue: data.groupBy ?? '' }), dataIndex: 'group' },
              ...pivot.splits.map((split) => ({ title: split, key: split, align: 'right' as const, render: (_: unknown, r: (typeof pivot.rows)[number]) => r.values[split] ?? 0 })),
              { title: t('projects.reports.total'), dataIndex: 'total', align: 'right' as const },
            ]}
          />
        )
      }
      const rows = data.series.map((p) => ({ group: label(p.group), split: label(p.split), value: p.value }))
      if (data.chart === 'pie')
        return chart('pie', { data: rows, angleField: 'value', colorField: 'group', innerRadius: 0.6, label: false, scale: { color: { range: palette } }, legend: { color: { position: 'right', maxRows: 8 } } })
      return chart('bar', {
        data: rows,
        xField: 'group',
        yField: 'value',
        ...(data.chart === 'stacked-bar' && data.splitBy ? { colorField: 'split', stack: true, scale: { color: { range: palette } } } : { style: { fill: token.colorPrimary } }),
      })
    }
    case 'query-count': {
      const data = report.data as QueryResultDto
      return (
        <div className="flex h-full items-center justify-center">
          <Statistic value={data.total} />
        </div>
      )
    }
    case 'query-list': {
      const data = report.data as QueryResultDto
      const rows = data.rows.filter((r) => r.matched).slice(0, spec.config.limit ?? 10)
      return (
        <div className="h-full overflow-auto">
          <Table
            size="small"
            pagination={false}
            rowKey="id"
            dataSource={rows}
            onRow={(r) => ({ onClick: () => onOpen?.(r.key), className: onOpen ? 'cursor-pointer' : undefined })}
            columns={[
              { title: t('projects.fields.key'), dataIndex: 'key', width: 90 },
              { title: t('projects.fields.title'), key: 'title', ellipsis: true, render: (_, r) => String(r.values.title ?? '') },
            ]}
            footer={data.total > rows.length ? () => t('projects.reports.moreRows', { count: data.total - rows.length }) : undefined}
          />
        </div>
      )
    }
  }

  function flow(data: FlowDto) {
    if (data.days.length === 0) return empty(t('projects.reports.noData'))
    const labels = names([...FLOW_CATEGORIES])
    const order = [...FLOW_CATEGORIES].reverse()
    return chart('area', {
      ...lines(flowSeries(data, labels), order.map((c) => labels[c]), [token.colorSuccess, token.colorWarning, token.colorPrimary, token.colorTextQuaternary]),
      stack: true,
      style: { fillOpacity: 0.6 },
    })
  }
}
