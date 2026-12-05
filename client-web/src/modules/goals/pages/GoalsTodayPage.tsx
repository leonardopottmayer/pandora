import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Alert, Button, Empty, Skeleton, Space, Typography, theme } from 'antd'
import { PlusOutlined, UnorderedListOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { StatTile } from '@/modules/finances/components/StatTile'
import { GoalCard } from '../components/GoalCard'
import { GoalFormModal } from '../components/GoalFormModal'
import { LogEntryModal } from '../components/LogEntryModal'
import { useGoalEntries, useGoals } from '../hooks/useGoals'
import { DAY, countsOn, daysIn, entriesFrom, evaluate, periodRange, type GoalState } from '../lib/goals'
import { GOAL_PERIODS, type GoalDto, type GoalEntryDto } from '../models'

const GROUPS = [...GOAL_PERIODS, 'deadline'] as const
type Group = (typeof GROUPS)[number]

/** Today (`/goals`): every active goal, grouped by its period, with a nudge for a daily goal left blank yesterday. */
export function GoalsTodayPage() {
  const { t, i18n } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const { timeZone, weekStartsOn } = usePreferences()
  const today = todayIn(timeZone)
  const todayStr = today.format(DAY)
  const yesterday = today.subtract(1, 'day')
  const [formOpen, setFormOpen] = useState(false)
  const [logging, setLogging] = useState<{ goal: GoalDto; day?: Dayjs } | null>(null)

  const { data: goals, isLoading } = useGoals()
  const list = useMemo(() => goals ?? [], [goals])
  const { data: entries } = useGoalEntries(entriesFrom(list, today), todayStr, undefined, list.length > 0)

  const byGoal = useMemo(() => {
    const map = new Map<string, GoalEntryDto[]>()
    for (const e of entries ?? []) map.set(e.goalId, [...(map.get(e.goalId) ?? []), e])
    return map
  }, [entries])

  const states = new Map<string, GoalState>(list.map((g) => [g.id, evaluate(g, byGoal.get(g.id) ?? [], today, weekStartsOn)]))
  const tones = list.map((g) => states.get(g.id)!.tone)
  const attention = list.filter((g) => ['warn', 'bad'].includes(states.get(g.id)!.tone))
  const longest = list.reduce<{ goal: GoalDto; count: number } | null>((best, g) => {
    const count = states.get(g.id)!.streak.current
    return count > (best?.count ?? 0) ? { goal: g, count } : best
  }, null)

  /** What frames a group: the week's days, how far into the month, quarter or year. */
  function groupNote(group: Group): string {
    if (group === 'deadline') return t('goals.groupNotes.deadline')
    if (group === 'day') return ''
    const r = periodRange(group, today, weekStartsOn)
    if (group === 'week') return t('goals.groupNotes.week', { from: r.start.format('DD/MM'), to: r.end.format('DD/MM') })
    return t('goals.groupNotes.dayOf', { day: today.diff(r.start, 'day') + 1, days: daysIn(r) })
  }

  const dateLine = new Intl.DateTimeFormat(i18n.language, { weekday: 'long', day: 'numeric', month: 'long' }).format(today.toDate())

  const blank = list.filter(
    (g) =>
      g.period === 'day' &&
      g.source === 'manual' &&
      g.startsOn <= yesterday.format(DAY) &&
      countsOn(g, yesterday) &&
      !(byGoal.get(g.id) ?? []).some((e) => e.occurredOn === yesterday.format(DAY)),
  )

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-6xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.goals')} description={`${dateLine.charAt(0).toUpperCase()}${dateLine.slice(1)}. ${t('goals.subtitle')}`} />
        <Space wrap>
          <Button icon={<UnorderedListOutlined />} onClick={() => navigate('/goals/all')}>
            {t('nav.goalsAll')}
          </Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setFormOpen(true)}>
            {t('goals.new')}
          </Button>
        </Space>
      </div>

      {list.length > 0 && (
        <div className="flex flex-wrap gap-3">
          <StatTile
            label={t('goals.tiles.onTrack')}
            value={entries ? <span style={{ color: token.colorSuccess }}>{tones.filter((x) => x === 'ok' || x === 'info').length}</span> : '—'}
            note={t('goals.tiles.ofGoals', { count: list.length })}
          />
          <StatTile
            label={t('goals.tiles.attention')}
            value={entries ? <span style={{ color: attention.length ? token.colorWarning : undefined }}>{attention.length}</span> : '—'}
            note={<span className="block max-w-56 truncate">{attention.length ? attention.map((g) => g.name).join(', ') : t('goals.tiles.allGood')}</span>}
          />
          <StatTile
            label={t('goals.tiles.longest')}
            value={longest ? t(`goals.streakOf.${longest.goal.period}`, { count: longest.count }) : '—'}
            note={longest?.goal.name ?? t('goals.tiles.noStreak')}
          />
        </div>
      )}

      {entries && blank.length > 0 && (
        <Alert
          type="info"
          showIcon
          message={
            <span className="flex flex-wrap items-center gap-x-1">
              {t('goals.yesterdayBlank')}
              {blank.map((g) => (
                <Button key={g.id} type="link" size="small" className="!px-1" onClick={() => setLogging({ goal: g, day: yesterday })}>
                  {g.name}
                </Button>
              ))}
            </span>
          }
        />
      )}

      {isLoading ? (
        <Skeleton active paragraph={{ rows: 6 }} />
      ) : list.length === 0 ? (
        <div className="rounded-xl py-10" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
          <Empty description={t('goals.empty')}>
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setFormOpen(true)}>
              {t('goals.new')}
            </Button>
          </Empty>
        </div>
      ) : (
        GROUPS.map((group) => {
          const inGroup = list.filter((g) => (g.period ?? 'deadline') === group)
          if (inGroup.length === 0) return null
          return (
            <section key={group} className="flex flex-col gap-3">
              <div className="flex flex-wrap items-baseline gap-x-2">
                <span className="text-xs font-semibold uppercase tracking-wider" style={{ color: token.colorTextSecondary }}>
                  {t(`goals.groups.${group}`)}
                </span>
                <Typography.Text type="secondary" className="text-xs tabular-nums">
                  {groupNote(group)}
                </Typography.Text>
              </div>
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3">
                {inGroup.map((g) => (
                  <GoalCard
                    key={g.id}
                    goal={g}
                    entries={byGoal.get(g.id) ?? []}
                    state={states.get(g.id)!}
                    today={today}
                    onLog={(goal) => setLogging({ goal })}
                  />
                ))}
              </div>
            </section>
          )
        })
      )}

      <GoalFormModal open={formOpen} goal={null} onClose={() => setFormOpen(false)} />
      <LogEntryModal goal={logging?.goal ?? null} day={logging?.day} onClose={() => setLogging(null)} />
    </div>
  )
}
