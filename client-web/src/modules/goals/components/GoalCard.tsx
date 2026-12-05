import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { App, Button, Progress, Rate, Tag, Typography, theme } from 'antd'
import { CheckOutlined, ExportOutlined, PlusOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { useAddEntry } from '../hooks/useGoals'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, periodRange, sourceLink, targetOn, type GoalState, type Tone } from '../lib/goals'
import type { GoalDto, GoalEntryDto } from '../models'
import { GoalIcon } from './GoalIcon'
import { GoalStatusTag } from './GoalStatusTag'
import { Sparkline } from './Sparkline'

/** A thin progress bar with an optional tick where the pace says the value should be by today (GO-6). */
function Track({ percent, color, mark }: { percent: number; color: string; mark?: number | null }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const clamp = (v: number) => Math.max(0, Math.min(100, v))
  return (
    <div className="relative mt-2 h-2 rounded-full" style={{ background: token.colorFillSecondary }}>
      <div className="absolute inset-y-0 left-0 rounded-full" style={{ width: `${clamp(percent)}%`, background: color }} />
      {mark != null && (
        <div
          title={t('goals.card.paceMark')}
          className="absolute -inset-y-1 w-0.5 rounded-sm"
          style={{ left: `calc(${clamp(mark)}% - 1px)`, background: token.colorText, opacity: 0.55 }}
        />
      )}
    </div>
  )
}

/** One goal on the Today panel: its current period (or its way to the deadline) in its display, and a quick way to log. */
export function GoalCard({
  goal,
  entries,
  state,
  today,
  onLog,
}: {
  goal: GoalDto
  entries: GoalEntryDto[]
  state: GoalState
  today: Dayjs
  onLog: (goal: GoalDto) => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const { weekStartsOn } = usePreferences()
  const f = useGoalFormat()
  const add = useAddEntry()
  const todayStr = today.format(DAY)
  const accent = goal.color ?? token.colorPrimary
  const toneColor: Record<Tone, string> = {
    ok: token.colorSuccess, info: accent, warn: token.colorWarning, bad: token.colorError, neutral: accent,
  }
  const target = targetOn(goal, todayStr)
  const loggedToday = entries.filter((e) => e.occurredOn === todayStr)
  const big = 'text-2xl font-semibold leading-tight tabular-nums'

  async function log(v: number | null) {
    try {
      await add.mutateAsync({ goalId: goal.id, body: { occurredOn: todayStr, occurredAt: null, value: v, note: null } })
      message.success(t('goals.logged'))
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.logError')))
    }
  }

  let body: ReactNode
  if (!state.progress && !state.projection) {
    // GO-14: the source cannot be read, or what it pointed to is gone.
    body = <Typography.Text type="secondary" className="text-xs">{t(`goals.sourceNotes.${state.status}`)}</Typography.Text>
  } else if (state.projection) {
    const p = state.projection
    const from = p.start ?? 0
    const span = p.target - from
    const percent = p.current === null || span === 0 ? 0 : ((p.current - from) / span) * 100
    const started = dayjs(goal.startsOn)
    const elapsed = (today.diff(started, 'day') / Math.max(1, dayjs(goal.deadline).diff(started, 'day'))) * 100
    body = (
      <div className="flex min-w-0 flex-col">
        <div>
          <span className={big}>{p.current === null ? '—' : f.amount(goal, p.current)}</span>{' '}
          <Typography.Text type="secondary">→ {f.amount(goal, p.target)}</Typography.Text>
        </div>
        <Track percent={percent} color={state.tone === 'bad' ? token.colorError : accent} mark={elapsed} />
        <Typography.Text type="secondary" className="mt-2 text-xs tabular-nums">
          {p.projectedOn ? t('goals.card.projected', { date: f.monthYear(p.projectedOn) }) : t(`goals.status.${p.status}`)}
          {' · '}
          {t('goals.card.deadline', { date: f.monthYear(dayjs(goal.deadline)) })}
        </Typography.Text>
        <Sparkline projection={p} color={accent} />
      </div>
    )
  } else {
    const p = state.progress!
    const v = p.value
    const color = goal.rule === 'at-most' || state.tone === 'bad' ? toneColor[state.tone] : accent
    const percent = v === null ? 0 : (v / p.target.target) * 100
    const of = p.target.targetMax === null ? f.amount(goal, p.target.target) : `${f.amount(goal, p.target.target)} – ${f.amount(goal, p.target.targetMax)}`
    const current = v === null ? '—' : f.amount(goal, v)

    let left: string
    if (v === null) left = t('goals.card.nothing')
    else if (goal.rule === 'at-most')
      left = v > p.target.target ? t('goals.card.over', { amount: f.amount(goal, v - p.target.target) }) : t('goals.card.free', { amount: f.amount(goal, p.target.target - v) })
    else if (p.target.targetMax !== null && v > p.target.targetMax) left = t('goals.card.over', { amount: f.amount(goal, v - p.target.targetMax) })
    else if (v >= p.target.target) left = t(goal.rule === 'between' ? 'goals.card.inRange' : 'goals.card.met')
    else left = t('goals.card.left', { amount: f.amount(goal, p.target.target - v) })
    if (goal.period !== 'day') {
      const days = p.range.end.diff(today, 'day')
      left += ` · ${days === 0 ? t('goals.card.lastDay') : t('goals.card.daysLeft', { count: days })}`
    }
    const sub = <Typography.Text type="secondary" className="text-xs tabular-nums">{left}</Typography.Text>
    const paceMark = p.expected === null ? null : (p.expected / p.target.target) * 100

    if (goal.kind === 'check' && goal.period === 'week') {
      // A weekly check is about which days: the week's days as dots, the marked ones in the goal's color.
      const week = periodRange('week', today, weekStartsOn)
      body = (
        <div className="flex min-w-0 flex-col gap-2">
          <div>
            <span className={big}>{f.number(v ?? 0)}</span>{' '}
            <Typography.Text type="secondary">{t('goals.card.ofThisWeek', { target: f.number(p.target.target) })}</Typography.Text>
          </div>
          <div className="flex gap-1.5">
            {Array.from({ length: 7 }, (_, i) => week.start.add(i, 'day')).map((day) => {
              const done = entries.some((e) => e.occurredOn === day.format(DAY))
              const isToday = day.isSame(today, 'day')
              return (
                <span
                  key={day.format(DAY)}
                  title={day.format('DD/MM')}
                  className="grid h-[26px] w-[26px] place-items-center rounded-full text-[11px]"
                  style={{
                    background: done ? accent : 'transparent',
                    color: done ? token.colorWhite : isToday ? token.colorPrimary : token.colorTextTertiary,
                    border: done ? 'none' : `${isToday ? 2 : 1}px solid ${isToday ? token.colorPrimary : token.colorBorder}`,
                    fontWeight: isToday ? 600 : undefined,
                    opacity: day.isAfter(today) ? 0.45 : 1,
                  }}
                >
                  {t(`goals.wd.${(day.day() + 6) % 7}`).charAt(0).toUpperCase()}
                </span>
              )
            })}
          </div>
          {sub}
        </div>
      )
    } else if (goal.display === 'ring')
      body = (
        <div className="flex items-center gap-4">
          <Progress type="circle" size={72} strokeWidth={9} percent={Math.min(100, Math.round(percent))} strokeColor={color} format={() => `${Math.round(percent)}%`} />
          <div className="flex min-w-0 flex-col">
            <div>
              <span className={big}>{current}</span> <Typography.Text type="secondary">{t('goals.card.of', { target: of })}</Typography.Text>
            </div>
            {sub}
          </div>
        </div>
      )
    else if (goal.display === 'number')
      body = (
        <div className="flex min-w-0 flex-col">
          <span className="text-3xl font-semibold leading-tight tabular-nums">{current}</span>
          <Typography.Text type="secondary" className="text-xs tabular-nums">
            {t('goals.card.target', { target: of })} · {left}
          </Typography.Text>
        </div>
      )
    else if (goal.display === 'streak')
      body = (
        <div className="flex min-w-0 flex-col">
          <span className={big}>{t(`goals.streakOf.${goal.period}`, { count: state.streak.current })}</span>
          <Typography.Text type="secondary" className="text-xs tabular-nums">
            {t('goals.card.best', { best: t(`goals.streakOf.${goal.period}`, { count: state.streak.best }) })} · {current} / {of}
          </Typography.Text>
        </div>
      )
    else
      body = (
        <div className="flex min-w-0 flex-col">
          <div>
            <span className={big}>{current}</span> <Typography.Text type="secondary">{t('goals.card.of', { target: of })}</Typography.Text>
          </div>
          <Track percent={percent} color={color} mark={paceMark} />
          <div className="mt-2">{sub}</div>
        </div>
      )
  }

  const streakNote = goal.display !== 'streak' && state.streak.current > 0 ? t(`goals.streakOf.${goal.period}`, { count: state.streak.current }) : null

  return (
    <div
      role="link"
      tabIndex={0}
      aria-label={goal.name}
      onClick={() => navigate(`/goals/${goal.id}`)}
      onKeyDown={(e) => e.key === 'Enter' && navigate(`/goals/${goal.id}`)}
      className="flex min-w-0 cursor-pointer flex-col gap-3 rounded-xl px-4 py-3.5 transition-shadow hover:shadow-md"
      style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
    >
      <div className="flex min-w-0 items-center gap-2.5">
        <GoalIcon goal={goal} color={accent} />
        <div className="flex min-w-0 flex-1 flex-col">
          <Typography.Text strong className="truncate">
            {goal.name}
          </Typography.Text>
          <Typography.Text type="secondary" className="truncate text-xs">
            {f.sentence(goal, target?.target ?? null, target?.targetMax ?? null)}
          </Typography.Text>
        </div>
        {goal.source !== 'manual' && <Tag className="!m-0">{t('goals.financesTag')}</Tag>}
        <GoalStatusTag status={state.status} />
      </div>

      {body}

      <div className="flex items-center justify-between gap-2" onClick={(e) => e.stopPropagation()} onKeyDown={(e) => e.stopPropagation()}>
        <Typography.Text type="secondary" className="truncate text-xs">
          {streakNote}
        </Typography.Text>
        {goal.source !== 'manual' ? (
          <Button size="small" icon={<ExportOutlined />} onClick={() => navigate(sourceLink(goal)!)}>
            {t('goals.seeInFinances')}
          </Button>
        ) : goal.kind === 'check' ? (
          loggedToday.length > 0 ? (
            <Button size="small" icon={<CheckOutlined />} disabled>
              {t('goals.done')}
            </Button>
          ) : (
            <Button size="small" icon={<CheckOutlined />} loading={add.isPending} onClick={() => log(null)}>
              {t('goals.doneToday')}
            </Button>
          )
        ) : goal.kind === 'scale' ? (
          <Rate value={loggedToday.at(-1)?.value ?? 0} onChange={(v) => v > 0 && log(v)} aria-label={t('goals.log')} />
        ) : (
          <div className="flex flex-wrap justify-end gap-1.5">
            {/* GO-18: the goal's shortcuts log in one click. */}
            {goal.quickValues.map((q) => (
              <Button key={q} size="small" disabled={add.isPending} onClick={() => log(q)}>
                +{f.amount(goal, q)}
              </Button>
            ))}
            <Button size="small" icon={<PlusOutlined />} onClick={() => onLog(goal)}>
              {t('goals.log')}
            </Button>
          </div>
        )}
      </div>
    </div>
  )
}
