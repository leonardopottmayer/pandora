import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Empty, Result, Segmented, Select, Skeleton, Tooltip, Typography, theme } from 'antd'
import dayjs from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import type { StateCategory } from '../models'
import { useItems, useProject } from '../hooks/useProjects'
import { useRoadmap } from '../hooks/useReports'
import { barOf, monthsOf, roadmapScale, xOf, type RoadmapZoom } from '../lib/reports'
import { ProjectViews } from '../components/ProjectViews'
import { ItemDrawer } from '../components/ItemDrawer'

const ROW = 32
const HEADER = 28
const LABELS = 220

/** `projects/:key/roadmap`: one level's items on a timeline by their dates, with releases, today and dependencies. */
export function RoadmapPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { timeZone } = usePreferences()
  const [params, setParams] = useSearchParams()
  const levelId = params.get('level') ?? undefined
  const zoom = (params.get('zoom') as RoadmapZoom | null) ?? 'month'
  const openKey = params.get('item')
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: items = [] } = useItems(key)
  const roadmap = useRoadmap(key, levelId)

  const setParam = (name: string, value: string | null) =>
    setParams((p) => {
      if (value) p.set(name, value)
      else p.delete(name)
      return p
    })

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />

  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }
  const colors: Record<StateCategory, string> = {
    proposed: token.colorTextQuaternary,
    'in-progress': token.colorPrimary,
    resolved: token.colorWarning,
    completed: token.colorSuccess,
    removed: token.colorTextQuaternary,
  }

  function timeline() {
    if (roadmap.isLoading || !roadmap.data) return <Skeleton active />
    const { items: all, dependencies, releases } = roadmap.data
    const today = todayIn(timeZone).format('YYYY-MM-DD')
    const scale = roadmapScale([...all.flatMap((i) => [i.startDate, i.endDate]), ...releases.map((r) => r.targetDate)], today, zoom)
    const dated = all
      .map((item) => ({ item, bar: barOf(item, scale) }))
      .filter((r): r is { item: (typeof all)[number]; bar: NonNullable<ReturnType<typeof barOf>> } => r.bar !== null)
      .sort((a, b) => a.bar.left - b.bar.left || a.item.key.localeCompare(b.item.key))
    const undated = all.filter((i) => !barOf(i, scale))
    const rowOf = new Map(dated.map((r, i) => [r.item.id, i]))
    const height = HEADER + dated.length * ROW
    const mid = (i: number) => HEADER + i * ROW + ROW / 2

    return (
      <div className="flex flex-col gap-4">
        {dated.length === 0 ? (
          <Empty description={t('projects.roadmap.noDated')} />
        ) : (
          <div className="flex overflow-hidden rounded-xl" style={panel}>
            <div className="shrink-0" style={{ width: LABELS, borderInlineEnd: `1px solid ${token.colorBorderSecondary}` }}>
              <div style={{ height: HEADER }} />
              {dated.map(({ item }) => (
                <div key={item.id} className="flex items-center px-3" style={{ height: ROW }}>
                  <Typography.Link ellipsis onClick={() => setParam('item', item.key)}>
                    {item.key} · {item.title}
                  </Typography.Link>
                </div>
              ))}
            </div>
            <div className="min-w-0 flex-1 overflow-x-auto">
              <div className="relative" style={{ width: scale.width, height }}>
                {monthsOf(scale).map((m) => (
                  <div
                    key={m.label}
                    className="absolute top-0 px-1 text-xs"
                    style={{ left: m.left, width: m.width, height, borderInlineStart: `1px solid ${token.colorBorderSecondary}`, color: token.colorTextSecondary }}
                  >
                    {m.label}
                  </div>
                ))}
                {releases.filter((r) => r.targetDate).map((r) => (
                  <Tooltip key={r.id} title={`${r.name} · ${dayjs(r.targetDate).format('DD/MM/YYYY')}`}>
                    <div
                      className="absolute top-0 text-xs"
                      style={{ left: xOf(r.targetDate!, scale), height, borderInlineStart: `2px dashed ${token.colorWarning}`, color: token.colorWarning }}
                    >
                      <span className="ml-1 whitespace-nowrap">{r.name}</span>
                    </div>
                  </Tooltip>
                ))}
                <div
                  aria-label={t('projects.roadmap.today')}
                  className="absolute top-0"
                  style={{ left: xOf(today, scale), height, borderInlineStart: `2px solid ${token.colorError}` }}
                />
                <svg className="pointer-events-none absolute inset-0" width={scale.width} height={height}>
                  <defs>
                    <marker id="roadmap-arrow" markerWidth="6" markerHeight="6" refX="5" refY="3" orient="auto">
                      <path d="M0,0 L6,3 L0,6 z" fill={token.colorTextSecondary} />
                    </marker>
                  </defs>
                  {dependencies.map((d) => {
                    const from = rowOf.get(d.fromItemId)
                    const to = rowOf.get(d.toItemId)
                    if (from === undefined || to === undefined) return null
                    const x1 = dated[from].bar.left + dated[from].bar.width
                    const x2 = dated[to].bar.left
                    const bend = Math.max(x1 + 8, x2 - 8)
                    return (
                      <path
                        key={`${d.fromItemId}-${d.toItemId}`}
                        d={`M${x1},${mid(from)} H${bend} V${mid(to)} H${x2}`}
                        fill="none"
                        stroke={token.colorTextSecondary}
                        markerEnd="url(#roadmap-arrow)"
                      />
                    )
                  })}
                </svg>
                {dated.map(({ item, bar }, i) => (
                  <Tooltip
                    key={item.id}
                    title={`${item.key} · ${t(`projects.categories.${item.category}`)} · ${[item.startDate, item.endDate].filter(Boolean).map((d) => dayjs(d).format('DD/MM/YYYY')).join(' → ')}`}
                  >
                    <button
                      type="button"
                      aria-label={item.title}
                      className="absolute cursor-pointer rounded-md border-0 p-0"
                      onClick={() => setParam('item', item.key)}
                      style={{
                        top: HEADER + i * ROW + 6,
                        left: bar.left,
                        width: bar.point ? 12 : Math.max(bar.width, 6),
                        height: ROW - 12,
                        background: colors[item.category],
                        borderRadius: bar.point ? '50%' : undefined,
                      }}
                    />
                  </Tooltip>
                ))}
              </div>
            </div>
          </div>
        )}
        {undated.length > 0 && (
          <div className="flex flex-col gap-2 rounded-xl p-4" style={panel}>
            <Typography.Text strong>{t('projects.roadmap.undated', { count: undated.length })}</Typography.Text>
            {undated.map((item) => (
              <Typography.Link key={item.id} onClick={() => setParam('item', item.key)}>
                {item.key} · {item.title}
              </Typography.Link>
            ))}
          </div>
        )}
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <PageHeading title={detail.project.name} description={t('projects.roadmap.subtitle')} />
        <ProjectViews projectKey={key} current="roadmap" />
      </div>
      <div className="flex flex-wrap items-center gap-3">
        <Select
          className="min-w-44"
          aria-label={t('projects.roadmap.level')}
          value={levelId ?? roadmap.data?.levelId}
          onChange={(v: string) => setParam('level', v)}
          options={detail.levels.map((l) => ({ value: l.id, label: l.name }))}
        />
        <Segmented
          value={zoom}
          onChange={(v) => setParam('zoom', v === 'month' ? null : String(v))}
          options={[
            { value: 'month', label: t('projects.roadmap.zoomMonth') },
            { value: 'quarter', label: t('projects.roadmap.zoomQuarter') },
          ]}
        />
      </div>
      {timeline()}
      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => setParam('item', null)} onOpen={(k) => setParam('item', k)} />
    </div>
  )
}
