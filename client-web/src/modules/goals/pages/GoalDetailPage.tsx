import { useMemo, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useParams } from 'react-router-dom'
import { App, Button, Dropdown, Empty, Segmented, Skeleton, Space, Typography, theme } from 'antd'
import { EditOutlined, EllipsisOutlined, ExportOutlined, LeftOutlined, PlusOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { StatTile } from '@/modules/finances/components/StatTile'
import { BarsChart, DeadlineChart, Heatmap, TrendChart } from '../components/GoalCharts'
import { GoalFormModal } from '../components/GoalFormModal'
import { GoalIcon } from '../components/GoalIcon'
import { GoalStatusTag } from '../components/GoalStatusTag'
import { LogEntryModal } from '../components/LogEntryModal'
import { useDeleteEntry, useDeleteGoal, useGoalEntries, useGoals, useSetGoalArchived } from '../hooks/useGoals'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, entriesFrom, evaluate, history, isSum, sourceLink, targetOn } from '../lib/goals'
import { EVERY_DAY, type GoalEntryDto } from '../models'

const OLDER_SHOWN = 50

/** A bordered panel with a title row, the screen's one container. */
function Panel({ title, extra, children }: { title: string; extra?: ReactNode; children: ReactNode }) {
  const { token } = theme.useToken()
  return (
    <section
      aria-label={title}
      className="min-w-0 overflow-hidden rounded-xl"
      style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
    >
      <div className="flex min-h-12 flex-wrap items-center justify-between gap-2 px-4 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{title}</Typography.Text>
        {extra}
      </div>
      {children}
    </section>
  )
}

/** One goal (`/goals/:id`): its figures, its history (bars, trend, calendar or the way to the deadline) and its entries. */
export function GoalDetailPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const { timeZone, weekStartsOn } = usePreferences()
  const today = todayIn(timeZone)
  const todayStr = today.format(DAY)
  const f = useGoalFormat()
  const [editing, setEditing] = useState(false)
  const [logging, setLogging] = useState(false)
  const [mode, setMode] = useState<'bars' | 'trend' | 'calendar'>('bars')
  const [showOlder, setShowOlder] = useState(false)

  // There is no single-goal endpoint: the lists are small and usually cached from the Today panel.
  const active = useGoals(false)
  const archived = useGoals(true)
  const goal = active.data?.find((g) => g.id === id) ?? archived.data?.find((g) => g.id === id)
  const { data: entries } = useGoalEntries(goal ? entriesFrom([goal], today) : '', todayStr, id, !!goal)
  const list = useMemo(() => entries ?? [], [entries])

  const setArchived = useSetGoalArchived()
  const deleteGoal = useDeleteGoal()
  const deleteEntry = useDeleteEntry()

  if (!goal) {
    if (active.isLoading || archived.isLoading) return <Skeleton active paragraph={{ rows: 8 }} />
    return <Empty description={t('goals.detail.notFound')} />
  }
  const g = goal

  function confirmDelete() {
    modal.confirm({
      title: t('goals.deleteConfirm'),
      content: g.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await deleteGoal.mutateAsync(g.id)
          message.success(t('goals.deleted'))
          navigate('/goals')
        } catch (err) {
          message.error(toErrorMessage(err, t('goals.saveError')))
          throw err
        }
      },
    })
  }

  async function toggleArchived() {
    try {
      await setArchived.mutateAsync({ id: g.id, archived: !g.archivedAt })
      message.success(t(g.archivedAt ? 'goals.unarchived' : 'goals.archived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.saveError')))
    }
  }

  function confirmDeleteEntry(entry: GoalEntryDto) {
    modal.confirm({
      title: t('goals.deleteEntryConfirm'),
      content: `${dayjs(entry.occurredOn).format('DD/MM/YYYY')} · ${f.amount(g, entry.value)}`,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await deleteEntry.mutateAsync({ goalId: g.id, entryId: entry.id })
          message.success(t('goals.entryDeleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('goals.saveError')))
          throw err
        }
      },
    })
  }

  const state = evaluate(g, list, today, weekStartsOn)
  const target = targetOn(g, todayStr)
  const accent = g.color ?? token.colorPrimary
  const newestFirst = [...list].sort(
    (a, b) => b.occurredOn.localeCompare(a.occurredOn) || (b.occurredAt ?? '').localeCompare(a.occurredAt ?? '') || b.createdAt.localeCompare(a.createdAt),
  )

  let tiles: ReactNode
  let chart: ReactNode
  let shown: GoalEntryDto[]
  if (!state.progress && !state.projection) {
    // GO-14: the source cannot be read, or what it pointed to is gone.
    tiles = null
    chart = (
      <Panel title={t('goals.detail.history')}>
        <Empty className="py-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t(`goals.sourceNotes.${state.status}`)} />
      </Panel>
    )
    shown = []
  } else if (state.projection) {
    const p = state.projection
    const from = p.start ?? 0
    const share = p.current === null || p.target === from ? 0 : Math.round(((p.current - from) / (p.target - from)) * 100)
    const perDay = p.trend?.slope ?? null
    const signed = (v: number) => `${v < 0 ? '−' : '+'}${f.amount(g, Math.abs(v))}`
    tiles = (
      <>
        <StatTile
          label={t('goals.detail.now')}
          value={p.current === null ? '—' : f.amount(g, p.current)}
          note={p.points.length ? t('goals.detail.startedAt', { value: f.amount(g, from), date: f.monthYear(dayjs(p.points[0].day)) }) : null}
        />
        <StatTile
          label={t('goals.detail.left')}
          value={p.current === null ? '—' : f.amount(g, Math.abs(p.target - p.current))}
          note={t('goals.detail.shareOfWay', { percent: Math.max(0, share) })}
        />
        <StatTile
          label={t('goals.detail.projected')}
          value={p.projectedOn ? f.monthYear(p.projectedOn) : '—'}
          note={t('goals.detail.until', { date: dayjs(g.deadline).format('DD/MM/YYYY') })}
        />
        <StatTile
          label={t('goals.detail.perMonth')}
          value={p.perMonth === null || p.status === 'reached' ? '—' : t('goals.detail.monthly', { amount: signed(p.perMonth) })}
          note={
            p.status === 'on-pace'
              ? t('goals.detail.alreadyAtPace')
              : perDay !== null
                ? t('goals.detail.currentPace', { amount: t('goals.detail.monthly', { amount: signed(perDay * 30.44) }) })
                : null
          }
        />
      </>
    )
    chart = (
      <Panel title={t('goals.charts.evolution')}>
        <div className="px-4 py-3">
          <DeadlineChart goal={g} projection={p} color={accent} />
        </div>
      </Panel>
    )
    shown = newestFirst.slice(0, showOlder ? OLDER_SHOWN : 10)
  } else {
    const p = state.progress!
    const results = history(g, list, today, weekStartsOn, g.period === 'day' ? 7 * 18 : 13)
    const bars = g.period === 'day' ? results.slice(-31) : results
    // The last 12 closed periods that count, for the average and how many were met.
    const closed = results.slice(0, -1).filter((r) => r.counts).slice(-12)
    const valued = closed.filter((r) => r.value !== null)
    const average = valued.length ? valued.reduce((s, r) => s + r.value!, 0) / valued.length : null
    const met = closed.filter((r) => r.met).length
    const unit = (count: number) => t(`goals.detail.lastPeriods.${g.period}`, { count })
    const targetText = p.target.targetMax === null ? f.amount(g, p.target.target) : `${f.amount(g, p.target.target)} – ${f.amount(g, p.target.targetMax)}`
    tiles = (
      <>
        <StatTile
          label={t(`goals.groups.${g.period}`)}
          value={p.value === null ? '—' : f.amount(g, p.value)}
          note={`${t(g.rule === 'at-most' ? 'goals.detail.limitOf' : 'goals.detail.targetOf', { target: targetText })}${p.expected !== null ? ` · ${t('goals.detail.expectedNote', { amount: f.amount(g, p.expected) })}` : ''}`}
        />
        <StatTile
          label={t('goals.detail.streak')}
          value={state.streak.current > 0 ? t(`goals.streakOf.${g.period}`, { count: state.streak.current }) : '—'}
          note={state.streak.best > 0 ? t('goals.card.best', { best: t(`goals.streakOf.${g.period}`, { count: state.streak.best }) }) : t('goals.tiles.noStreak')}
        />
        <StatTile
          label={t('goals.detail.average')}
          value={average === null ? '—' : f.amount(g, Math.round(average * 100) / 100)}
          note={closed.length ? unit(closed.length) : t('goals.detail.noClosed')}
        />
        <StatTile
          label={t(g.rule === 'at-most' ? 'goals.detail.stayedWithin' : 'goals.detail.metCount')}
          value={closed.length ? t('goals.detail.xOfY', { x: met, y: closed.length }) : '—'}
          note={closed.length ? unit(closed.length) : t('goals.detail.noClosed')}
        />
      </>
    )
    const modes = [
      { value: 'bars', label: t('goals.charts.bars') },
      ...(g.period === 'day' ? [{ value: 'calendar', label: t('goals.charts.calendar') }] : []),
      { value: 'trend', label: t('goals.charts.trend') },
    ]
    const current = modes.some((m) => m.value === mode) ? mode : 'bars'
    chart = (
      <Panel title={t('goals.detail.history')} extra={<Segmented size="small" value={current} onChange={(v) => setMode(v as typeof mode)} options={modes} />}>
        <div className="px-4 py-3">
          {current === 'calendar' ? (
            <Heatmap goal={g} results={results} today={today} weekStartsOn={weekStartsOn} color={accent} />
          ) : current === 'trend' ? (
            <TrendChart goal={g} results={bars} color={accent} />
          ) : (
            <BarsChart goal={g} results={bars} color={accent} />
          )}
        </div>
      </Panel>
    )
    const from = p.range.start.format(DAY)
    shown = showOlder ? newestFirst.slice(0, OLDER_SHOWN) : newestFirst.filter((e) => e.occurredOn >= from)
  }

  const howItWorks: [string, string][] = [
    [t('goals.howItWorks.entersBy'), t(`goals.howItWorks.source.${g.source}`)],
    [t('goals.howItWorks.countsAsLabel'), t(`goals.howItWorks.countsAs.${g.kind}`)],
  ]
  if (g.shape === 'recurring' && g.period !== 'day' && isSum(g.kind))
    howItWorks.push([t('goals.howItWorks.pace'), t(g.pace ? 'goals.howItWorks.paceOn' : 'goals.howItWorks.paceOff')])
  if (g.period === 'day' && g.weekdays !== EVERY_DAY)
    howItWorks.push([t('goals.howItWorks.days'), [0, 1, 2, 3, 4, 5, 6].filter((i) => g.weekdays & (1 << i)).map((i) => t(`goals.wd.${i}`)).join(', ')])
  if (g.currency) howItWorks.push([t('goals.form.currency'), g.currency])
  if (g.reminderTimes.length) howItWorks.push([t('goals.form.reminderTimes'), g.reminderTimes.join(', ')])
  if (g.quickValues.length) howItWorks.push([t('goals.form.quickValues'), g.quickValues.map((q) => `+${f.amount(g, q)}`).join(', ')])
  howItWorks.push([t('goals.howItWorks.since'), dayjs(g.startsOn).format('DD/MM/YYYY')])
  if (g.targets.length > 1)
    howItWorks.push([
      t('goals.howItWorks.targets'),
      g.targets.map((x) => t('goals.howItWorks.targetFrom', { target: g.source === 'budget' && x.target === 0 ? t('goals.status.no-budget') : f.amount(g, x.target), date: dayjs(x.startsOn).format('DD/MM') })).join(' · '),
    ])

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-6xl flex-col gap-6">
      <div className="flex flex-col gap-2">
        <Button type="link" size="small" icon={<LeftOutlined />} className="!self-start !px-0" onClick={() => navigate('/goals')}>
          {t('nav.goals')}
        </Button>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="flex min-w-0 items-center gap-3">
            <GoalIcon goal={g} color={accent} size={40} />
            <div className="flex min-w-0 flex-col">
              <div className="flex flex-wrap items-center gap-2">
                <Typography.Title level={4} className="!mb-0">
                  {g.name}
                </Typography.Title>
                <GoalStatusTag status={state.status} />
              </div>
              <Typography.Text type="secondary">{f.sentence(g, target?.target ?? null, target?.targetMax ?? null)}</Typography.Text>
            </div>
          </div>
          <Space wrap>
            <Button icon={<EditOutlined />} onClick={() => setEditing(true)}>
              {t('common.edit')}
            </Button>
            {g.source === 'manual' ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={() => setLogging(true)}>
                {t('goals.log')}
              </Button>
            ) : (
              <Button type="primary" icon={<ExportOutlined />} onClick={() => navigate(sourceLink(g)!)}>
                {t('goals.seeInFinances')}
              </Button>
            )}
            <Dropdown
              trigger={['click']}
              placement="bottomRight"
              menu={{
                items: [
                  { key: 'archive', label: t(g.archivedAt ? 'goals.unarchive' : 'goals.archive'), onClick: toggleArchived },
                  { type: 'divider' },
                  { key: 'delete', danger: true, label: t('common.delete'), onClick: confirmDelete },
                ],
              }}
            >
              <Button icon={<EllipsisOutlined />} aria-label={t('goals.moreActions', { name: g.name })} />
            </Dropdown>
          </Space>
        </div>
      </div>

      <div className="flex flex-wrap gap-3">{tiles}</div>

      <div className="grid min-w-0 grid-cols-1 gap-4 lg:grid-cols-[minmax(0,1fr)_280px]">
        <div className="flex min-w-0 flex-col gap-4">
          {chart}
          <Panel
            title={t(showOlder ? 'goals.detail.recentEntries' : g.shape === 'deadline' ? 'goals.detail.lastEntries' : 'goals.detail.periodEntries')}
            extra={
              <Button type="link" size="small" className="!px-0" onClick={() => setShowOlder(!showOlder)}>
                {t(showOlder ? 'goals.detail.showLess' : 'goals.detail.showOlder')}
              </Button>
            }
          >
            {shown.length === 0 ? (
              <Empty className="py-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('goals.detail.noPeriodEntries')} />
            ) : (
              shown.map((e, i) => (
                <div key={e.id} className="flex items-center gap-3 px-4 py-2.5" style={i ? { borderTop: `1px solid ${token.colorBorderSecondary}` } : undefined}>
                  <Typography.Text type="secondary" className="w-28 shrink-0 text-[13px] tabular-nums">
                    {`${t(`goals.wd.${(dayjs(e.occurredOn).day() + 6) % 7}`)} ${dayjs(e.occurredOn).format('DD/MM')}`}
                    {e.occurredAt && ` · ${e.occurredAt.slice(0, 5)}`}
                  </Typography.Text>
                  <span className="min-w-0 flex-1 truncate">
                    {e.note ?? t(e.computed ? `goals.detail.sourceEntry.${g.source}` : g.kind === 'check' ? 'goals.done' : 'goals.detail.entry')}
                  </span>
                  <span className="font-semibold tabular-nums">{g.kind === 'check' ? '✓' : f.amount(g, e.value)}</span>
                  {e.computed ? (
                    <span className="w-6" />
                  ) : (
                  <Dropdown
                    trigger={['click']}
                    placement="bottomRight"
                    menu={{ items: [{ key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDeleteEntry(e) }] }}
                  >
                    <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('goals.entryActions', { date: dayjs(e.occurredOn).format('DD/MM/YYYY') })} />
                  </Dropdown>
                  )}
                </div>
              ))
            )}
          </Panel>
        </div>

        <Panel title={t('goals.howItWorks.title')}>
          <dl className="m-0 grid grid-cols-[auto_1fr] gap-x-3 gap-y-1.5 px-4 py-3 text-[13px]">
            {howItWorks.map(([label, value]) => (
              <div key={label} className="contents">
                <dt style={{ color: token.colorTextTertiary }}>{label}</dt>
                <dd className="m-0">{value}</dd>
              </div>
            ))}
          </dl>
        </Panel>
      </div>

      <GoalFormModal open={editing} goal={g} onClose={() => setEditing(false)} />
      <LogEntryModal goal={logging ? g : null} onClose={() => setLogging(false)} />
    </div>
  )
}
