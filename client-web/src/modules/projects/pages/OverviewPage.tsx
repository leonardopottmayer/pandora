import { useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Progress, Skeleton, Typography, theme } from 'antd'
import dayjs from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { formatDate } from '@/modules/finances/lib/format'
import { useAuth } from '@/modules/identity/context/auth-context'
import type { StateCategory, WorkItemSummaryDto } from '../models'
import { useItems, useProject } from '../hooks/useProjects'
import { useIterations, useSprint } from '../hooks/usePlanning'
import { useOpenItem } from '../hooks/useOpenItem'
import { processLookup } from '../lib/process'
import { sprintsOf } from '../lib/planning'
import { ItemTypeMark, StateLabel } from '../components/ProcessMarks'
import { ProjectPicker } from '../components/ProjectPicker'

const GUIDE_HIDDEN = 'pandora.projects.guideHidden'
/** In progress with no change for this long counts as stuck. */
const STALE_DAYS = 14
const DONE: StateCategory[] = ['resolved', 'completed', 'removed']

/** `projects/:key`: the project at a glance — how work flows, the current sprint, what needs attention, what is with me, what changed. */
export function OverviewPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { user } = useAuth()
  const openItem = useOpenItem()
  const { data: detail } = useProject(key)
  const { data: items, isLoading } = useItems(key)
  const { data: tree = [] } = useIterations(key)
  const active = sprintsOf(tree).find((s) => s.state === 'active')
  const { data: sprint } = useSprint(key, active?.id)
  const [guideHidden, setGuideHidden] = useState(() => localStorage.getItem(GUIDE_HIDDEN) === '1')

  if (!detail || isLoading || !items) return <Skeleton active />

  const lookup = processLookup(detail)
  const category = (i: Pick<WorkItemSummaryDto, 'stateId'>) => lookup.stateOf(i)?.category
  const isOpen = (i: WorkItemSummaryDto) => !DONE.includes(category(i)!)
  const today = dayjs().startOf('day')
  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }

  const count = (c: StateCategory[]) => items.filter((i) => c.includes(category(i)!)).length
  const overdue = items.filter((i) => isOpen(i) && i.dueDate && dayjs(i.dueDate).isBefore(today))
  const stale = items.filter(
    (i) => category(i) === 'in-progress' && !overdue.includes(i) && today.diff(dayjs(i.updatedAt ?? i.createdAt), 'day') >= STALE_DAYS,
  )
  const mine = items.filter((i) => isOpen(i) && i.assigneeId === user?.id)
  const recent = [...items].sort((a, b) => (b.updatedAt ?? b.createdAt).localeCompare(a.updatedAt ?? a.createdAt)).slice(0, 8)

  const row = (i: WorkItemSummaryDto, note?: ReactNode) => (
    <button
      key={i.id}
      type="button"
      onClick={() => openItem(i.key)}
      className="flex w-full cursor-pointer items-center gap-2 rounded-md border-0 bg-transparent px-2 py-1.5 text-left"
      style={{ color: token.colorText }}
    >
      <ItemTypeMark type={lookup.typeOf(i)} />
      <span className="shrink-0 text-xs tabular-nums" style={{ color: token.colorTextSecondary }}>{i.key}</span>
      <span className="min-w-0 flex-1 truncate">{i.title}</span>
      {note ?? <StateLabel state={lookup.stateOf(i)} />}
    </button>
  )
  const box = (title: string, children: ReactNode, empty: string, isEmpty: boolean) => (
    <section className="flex flex-col gap-2 rounded-xl p-4" style={panel}>
      <Typography.Text strong>{title}</Typography.Text>
      {isEmpty ? <Typography.Text type="secondary" className="text-sm">{empty}</Typography.Text> : <div className="flex flex-col">{children}</div>}
    </section>
  )

  const steps = [1, 2, 3, 4] as const
  const sprintDone = sprint ? sprint.items.filter((i) => DONE.includes(category(i)!)).length : 0
  const daysLeft = active?.endDate ? dayjs(active.endDate).diff(today, 'day') : null

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={detail.project.name} description={detail.project.description ?? t('projects.nav.overviewHint')} />
        <ProjectPicker />
      </div>

      {!guideHidden && (
        <section className="flex flex-col gap-3 rounded-xl p-4" style={panel}>
          <div className="flex items-center justify-between gap-2">
            <Typography.Text strong>{t('projects.overview.guideTitle')}</Typography.Text>
            <Button
              size="small"
              type="text"
              onClick={() => {
                localStorage.setItem(GUIDE_HIDDEN, '1')
                setGuideHidden(true)
              }}
            >
              {t('projects.overview.guideClose')}
            </Button>
          </div>
          <ol className="m-0 grid list-none grid-cols-1 gap-3 p-0 sm:grid-cols-2 xl:grid-cols-4">
            {steps.map((n) => (
              <li key={n} className="flex gap-3">
                <span
                  className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-semibold"
                  style={{ background: token.colorPrimaryBg, color: token.colorPrimaryText }}
                >
                  {n}
                </span>
                <span className="flex flex-col">
                  <span className="text-sm font-medium">{t(`projects.overview.step${n}`)}</span>
                  <Typography.Text type="secondary" className="text-xs">{t(`projects.overview.step${n}Hint`)}</Typography.Text>
                </span>
              </li>
            ))}
          </ol>
        </section>
      )}

      <div className="grid grid-cols-3 gap-4">
        {(
          [
            ['open', count(['proposed'])],
            ['doing', count(['in-progress'])],
            ['done', count(['resolved', 'completed'])],
          ] as const
        ).map(([label, n]) => (
          <div key={label} className="flex flex-col rounded-xl p-4" style={panel}>
            <Typography.Text type="secondary" className="text-xs">{t(`projects.overview.${label}`)}</Typography.Text>
            <span className="text-2xl font-semibold tabular-nums">{n}</span>
          </div>
        ))}
      </div>

      <section className="flex flex-col gap-2 rounded-xl p-4" style={panel}>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <Typography.Text strong>
            {t('projects.overview.sprint')}
            {active && `: ${active.name}`}
          </Typography.Text>
          <Link to={`/projects/${key}/sprints`} className="text-sm">{t('projects.overview.goSprints')}</Link>
        </div>
        {!active ? (
          <Typography.Text type="secondary" className="text-sm">{t('projects.overview.noSprint')}</Typography.Text>
        ) : (
          <>
            <Progress percent={sprint && sprint.items.length ? Math.round((sprintDone / sprint.items.length) * 100) : 0} />
            <Typography.Text type="secondary" className="text-sm tabular-nums">
              {t('projects.overview.sprintProgress', { done: sprintDone, total: sprint?.items.length ?? 0 })}
              {daysLeft != null &&
                ' · ' + (daysLeft >= 0 ? t('projects.overview.daysLeft', { count: daysLeft }) : t('projects.overview.ended', { date: formatDate(active.endDate) }))}
            </Typography.Text>
            {active.goal && <Typography.Text className="text-sm">{active.goal}</Typography.Text>}
          </>
        )}
      </section>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
        {box(
          t('projects.overview.attention'),
          [
            ...overdue.map((i) => row(i, <Typography.Text type="danger" className="shrink-0 text-xs">{t('projects.overview.overdue', { date: formatDate(i.dueDate) })}</Typography.Text>)),
            ...stale.map((i) =>
              row(
                i,
                <Typography.Text type="warning" className="shrink-0 text-xs">
                  {t('projects.overview.stale', { count: today.diff(dayjs(i.updatedAt ?? i.createdAt), 'day') })}
                </Typography.Text>,
              ),
            ),
          ],
          t('projects.overview.attentionEmpty'),
          overdue.length + stale.length === 0,
        )}
        {box(t('projects.overview.mine'), mine.slice(0, 10).map((i) => row(i)), t('projects.overview.mineEmpty'), mine.length === 0)}
      </div>

      {box(
        t('projects.overview.recent'),
        recent.map((i) => row(i, <span className="shrink-0 text-xs tabular-nums" style={{ color: token.colorTextSecondary }}>{formatDate((i.updatedAt ?? i.createdAt).slice(0, 10))}</span>)),
        t('projects.overview.recentEmpty'),
        recent.length === 0,
      )}
    </div>
  )
}
