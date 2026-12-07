import { useTranslation } from 'react-i18next'
import { Form, InputNumber, Select } from 'antd'
import type { ProjectDetailDto, QueryChartKind, ReportMetric, SavedQueryDto, WidgetConfig } from '../../models'
import { useIterations, useReleases } from '../../hooks/usePlanning'
import { sprintsOf } from '../../lib/planning'
import { SYSTEM_FIELDS, fieldKind } from '../../lib/queries'
import { NEEDS_QUERY, type ReportSpec } from '../../lib/reports'

const CHARTS: QueryChartKind[] = ['bar', 'stacked-bar', 'pie', 'pivot', 'trend']
const METRICS: ReportMetric[] = ['points', 'hours', 'count']
const GROUP_KINDS = ['choice', 'user', 'tags', 'path', 'boolean', 'number']

interface ReportParamsProps {
  projectKey: string
  detail: ProjectDetailDto
  saved: SavedQueryDto[]
  spec: ReportSpec
  onChange: (config: WidgetConfig) => void
  /** `inline` for the Reports page's toolbar, `vertical` inside the widget editor. */
  layout?: 'inline' | 'vertical'
}

/** The settings of one report kind: its sprint or release, window, metric, saved query and chart. */
export function ReportParams({ projectKey, detail, saved, spec, onChange, layout = 'inline' }: ReportParamsProps) {
  const { t } = useTranslation()
  const { data: iterations = [] } = useIterations(projectKey)
  const { data: releases = [] } = useReleases(projectKey)
  const c = spec.config
  const set = (patch: Partial<WidgetConfig>) => onChange({ ...c, ...patch })

  const label = (field: string) => {
    const custom = detail.fields.find((f) => `custom:${f.id}` === field)
    return custom?.name ?? t(`projects.fields.${field}`, { defaultValue: field })
  }
  const allFields = [...SYSTEM_FIELDS.map(([f]) => f), ...detail.fields.map((f) => `custom:${f.id}`)]
  const groupFields = allFields
    .filter((f) => !['key', 'title', 'rank'].includes(f) && GROUP_KINDS.includes(fieldKind(f, detail.fields)))
    .map((f) => ({ value: f, label: label(f) }))
  const numberFields = allFields.filter((f) => fieldKind(f, detail.fields) === 'number')

  const queryOptions = saved.map((q) => ({ value: q.id, label: q.name }))
  const needsQuery = NEEDS_QUERY.includes(spec.kind)
  const sprintTarget = c.current ? 'current' : c.iterationId ? `i:${c.iterationId}` : c.releaseId ? `r:${c.releaseId}` : undefined
  const wide = { minWidth: 200 }

  return (
    <Form layout={layout} className={layout === 'inline' ? 'flex flex-wrap gap-y-2' : undefined}>
      {(spec.kind === 'burndown' || spec.kind === 'burnup') && (
        <Form.Item label={t('projects.reports.params.target')}>
          <Select
            style={wide}
            value={sprintTarget}
            placeholder={t('projects.reports.params.pickTarget')}
            onChange={(v: string) =>
              set({ current: v === 'current', iterationId: v.startsWith('i:') ? v.slice(2) : null, releaseId: v.startsWith('r:') ? v.slice(2) : null })
            }
            options={[
              { value: 'current', label: t('projects.reports.params.currentSprint') },
              { label: t('projects.reports.params.sprints'), options: sprintsOf(iterations).map((s) => ({ value: `i:${s.id}`, label: s.path })) },
              { label: t('projects.reports.params.releases'), options: releases.map((r) => ({ value: `r:${r.id}`, label: r.name })) },
            ]}
          />
        </Form.Item>
      )}
      {(spec.kind === 'burndown' || spec.kind === 'burnup' || spec.kind === 'velocity') && (
        <Form.Item label={t('projects.reports.params.metric')}>
          <Select
            style={{ minWidth: 120 }}
            value={c.metric ?? 'points'}
            onChange={(metric) => set({ metric })}
            options={METRICS.map((m) => ({ value: m, label: t(`projects.reports.metrics.${m}`) }))}
          />
        </Form.Item>
      )}
      {spec.kind === 'velocity' && (
        <Form.Item label={t('projects.reports.params.sprintCount')}>
          <InputNumber min={1} max={20} value={c.count ?? 6} onChange={(count) => set({ count: count ?? 6 })} />
        </Form.Item>
      )}
      {(spec.kind === 'cumulative-flow' || spec.kind === 'lead-cycle' || (spec.kind === 'query-chart' && c.chart === 'trend')) && (
        <Form.Item label={t('projects.reports.params.days')}>
          <InputNumber min={1} max={366} value={c.days ?? (spec.kind === 'lead-cycle' ? 90 : 30)} onChange={(days) => set({ days: days ?? undefined })} />
        </Form.Item>
      )}
      {spec.kind === 'trend' && (
        <Form.Item label={t('projects.reports.params.weeks')}>
          <InputNumber min={1} max={52} value={c.weeks ?? 12} onChange={(weeks) => set({ weeks: weeks ?? 12 })} />
        </Form.Item>
      )}
      {(spec.kind === 'cumulative-flow' || spec.kind === 'lead-cycle') && (
        <Form.Item label={t('projects.reports.params.level')}>
          <Select
            allowClear
            style={{ minWidth: 140 }}
            value={c.levelId ?? undefined}
            placeholder={t('projects.reports.params.allItems')}
            onChange={(levelId) => set({ levelId: levelId ?? null })}
            options={detail.levels.map((l) => ({ value: l.id, label: l.name }))}
          />
        </Form.Item>
      )}
      {(needsQuery || spec.kind === 'cumulative-flow' || spec.kind === 'lead-cycle' || spec.kind === 'trend') && (
        <Form.Item label={t('projects.reports.params.query')} required={needsQuery}>
          <Select
            aria-label={t('projects.reports.params.query')}
            allowClear={!needsQuery}
            showSearch
            optionFilterProp="label"
            style={wide}
            value={c.savedQueryId ?? undefined}
            placeholder={needsQuery ? t('projects.reports.params.pickQuery') : spec.kind === 'trend' ? t('projects.reports.params.bugs') : t('projects.reports.params.allItems')}
            onChange={(savedQueryId) => set({ savedQueryId: savedQueryId ?? null })}
            options={queryOptions}
          />
        </Form.Item>
      )}
      {spec.kind === 'query-chart' && (
        <>
          <Form.Item label={t('projects.reports.params.chart')}>
            <Select
              style={{ minWidth: 140 }}
              value={c.chart ?? 'bar'}
              onChange={(chart) => set({ chart })}
              options={CHARTS.map((k) => ({ value: k, label: t(`projects.reports.charts.${k}`) }))}
            />
          </Form.Item>
          {c.chart !== 'trend' && (
            <>
              <Form.Item label={t('projects.reports.params.groupBy')}>
                <Select style={{ minWidth: 140 }} showSearch optionFilterProp="label" value={c.groupBy ?? undefined} onChange={(groupBy) => set({ groupBy })} options={groupFields} />
              </Form.Item>
              {(c.chart === 'stacked-bar' || c.chart === 'pivot') && (
                <Form.Item label={t('projects.reports.params.splitBy')}>
                  <Select
                    allowClear
                    style={{ minWidth: 140 }}
                    showSearch
                    optionFilterProp="label"
                    value={c.splitBy ?? undefined}
                    onChange={(splitBy) => set({ splitBy: splitBy ?? null })}
                    options={groupFields}
                  />
                </Form.Item>
              )}
              <Form.Item label={t('projects.reports.params.aggregate')}>
                <Select
                  style={{ minWidth: 140 }}
                  value={c.aggregate ?? 'count'}
                  onChange={(aggregate) => set({ aggregate })}
                  options={[
                    { value: 'count', label: t('projects.reports.params.count') },
                    ...numberFields.map((f) => ({ value: `sum:${f}`, label: t('projects.reports.params.sum', { field: label(f) }) })),
                  ]}
                />
              </Form.Item>
            </>
          )}
        </>
      )}
      {spec.kind === 'query-list' && (
        <Form.Item label={t('projects.reports.params.limit')}>
          <InputNumber min={1} max={50} value={c.limit ?? 10} onChange={(limit) => set({ limit: limit ?? 10 })} />
        </Form.Item>
      )}
    </Form>
  )
}
