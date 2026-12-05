import dayjs, { type Dayjs } from 'dayjs'
import type { WeekStartsOn } from '@/modules/identity/models'
import type { GoalDto, GoalEntryDto, GoalKind, GoalPeriod, GoalRule, GoalTargetDto } from '../models'

// The rules the backend leaves to the screens: periods, aggregation, target in force, pace, status, streak and
// the deadline projection (GO-4 to GO-9 in docs/modules/goals/en/product-plan.md). Days are the user's days, as
// YYYY-MM-DD strings or Dayjs at midnight.

export const DAY = 'YYYY-MM-DD'

/** Inclusive first and last day. */
export interface Range {
  start: Dayjs
  end: Dayjs
}

export function periodRange(period: GoalPeriod, day: Dayjs, weekStartsOn: WeekStartsOn): Range {
  const d = day.startOf('day')
  switch (period) {
    case 'day':
      return { start: d, end: d }
    case 'week': {
      const start = d.subtract((d.day() - (weekStartsOn === 'monday' ? 1 : 0) + 7) % 7, 'day')
      return { start, end: start.add(6, 'day') }
    }
    case 'quarter': {
      const start = d.month(Math.floor(d.month() / 3) * 3).startOf('month')
      return { start, end: start.add(3, 'month').subtract(1, 'day') }
    }
    default:
      return { start: d.startOf(period), end: d.endOf(period).startOf('day') }
  }
}

export function previousRange(period: GoalPeriod, range: Range, weekStartsOn: WeekStartsOn): Range {
  return periodRange(period, range.start.subtract(1, 'day'), weekStartsOn)
}

export function daysIn(range: Range): number {
  return range.end.diff(range.start, 'day') + 1
}

/** GO-5: a daily goal counts only on its weekdays (bit 0 = Monday … bit 6 = Sunday); longer periods always count. */
export function countsOn(goal: Pick<GoalDto, 'period' | 'weekdays'> & Partial<Pick<GoalDto, 'source' | 'targets'>>, day: Dayjs): boolean {
  // GO-11: a month without a budget (before the first one, or target 0) is not judged.
  if (goal.source === 'budget' && goal.targets?.length) {
    const d = day.format(DAY)
    if (d < goal.targets[0].startsOn || targetOn({ targets: goal.targets }, d).target === 0) return false
  }
  return goal.period !== 'day' || (goal.weekdays & (1 << ((day.day() + 6) % 7))) !== 0
}

/** GO-4: the target valid on `day`; a day before every target period takes the first one. */
export function targetOn(goal: Pick<GoalDto, 'targets'>, day: string): GoalTargetDto {
  let found = goal.targets[0]
  for (const t of goal.targets) if (t.startsOn <= day) found = t
  return found
}

export const isSum = (kind: GoalKind) => kind === 'quantity' || kind === 'duration' || kind === 'check'

/** GO-18: only a quantity or a duration has shortcuts ("+250 ml"). */
export const hasShortcuts = (kind: GoalKind) => kind === 'quantity' || kind === 'duration'

function byTime(a: GoalEntryDto, b: GoalEntryDto) {
  return (
    a.occurredOn.localeCompare(b.occurredOn) ||
    (a.occurredAt ?? '').localeCompare(b.occurredAt ?? '') ||
    a.createdAt.localeCompare(b.createdAt)
  )
}

/** What a period's entries count as: the sum, the days marked, the last value or the average. Null when nothing was logged. */
export function aggregate(kind: GoalKind, entries: GoalEntryDto[]): number | null {
  if (kind === 'quantity' || kind === 'duration') return entries.reduce((s, e) => s + e.value, 0)
  if (kind === 'check') return new Set(entries.map((e) => e.occurredOn)).size
  if (entries.length === 0) return null
  if (kind === 'value') return [...entries].sort(byTime).at(-1)!.value
  return entries.reduce((s, e) => s + e.value, 0) / entries.length
}

/** Entries grouped by day, so walking periods back does not rescan the whole list. */
export function indexByDay(entries: GoalEntryDto[]): Map<string, GoalEntryDto[]> {
  const map = new Map<string, GoalEntryDto[]>()
  for (const e of entries) map.set(e.occurredOn, [...(map.get(e.occurredOn) ?? []), e])
  return map
}

export function entriesIn(byDay: Map<string, GoalEntryDto[]>, range: Range): GoalEntryDto[] {
  const out: GoalEntryDto[] = []
  for (let d = range.start; !d.isAfter(range.end); d = d.add(1, 'day')) out.push(...(byDay.get(d.format(DAY)) ?? []))
  return out
}

export function meets(rule: GoalRule, value: number | null, target: GoalTargetDto): boolean {
  if (value === null) return false
  if (rule === 'at-most') return value <= target.target
  if (rule === 'between') return value >= target.target && value <= (target.targetMax ?? Infinity)
  return value >= target.target
}

/** GO-6: what should be done by today, for a sum over a week or longer with the pace on; null otherwise. */
export function expectedBy(goal: GoalDto, target: GoalTargetDto, range: Range, today: Dayjs): number | null {
  if (goal.period === 'day' || !goal.pace || !isSum(goal.kind)) return null
  return (target.target * (today.diff(range.start, 'day') + 1)) / daysIn(range)
}

export type GoalStatus =
  | 'met' | 'on-pace' | 'behind' | 'open'
  | 'over' | 'near' | 'above-pace' | 'within'
  | 'above-range' | 'in-range' | 'below-range'
  | 'empty' | 'rest'
  | 'no-budget' | 'unavailable' | 'missing'

/** GO-7. `rest` is a day a daily goal does not count; `empty` a value or scale with nothing logged yet. */
export function statusOf(rule: GoalRule, value: number | null, target: GoalTargetDto, expected: number | null, counts = true): GoalStatus {
  if (!counts) return 'rest'
  if (value === null) return 'empty'
  if (rule === 'at-most') {
    if (value > target.target) return 'over'
    if (value >= target.target * 0.8) return 'near'
    return expected !== null && value > expected ? 'above-pace' : 'within'
  }
  if (rule === 'between') {
    if (value > (target.targetMax ?? Infinity)) return 'above-range'
    return value >= target.target ? 'in-range' : 'below-range'
  }
  if (value >= target.target) return 'met'
  if (expected === null) return 'open'
  return value >= expected ? 'on-pace' : 'behind'
}

export interface PeriodProgress {
  range: Range
  value: number | null
  target: GoalTargetDto
  expected: number | null
  status: GoalStatus
}

/** The current period of a recurring goal. `entries` are the goal's own. */
export function currentProgress(goal: GoalDto, entries: GoalEntryDto[], today: Dayjs, weekStartsOn: WeekStartsOn): PeriodProgress {
  const range = periodRange(goal.period!, today, weekStartsOn)
  const value = aggregate(goal.kind, entriesIn(indexByDay(entries), range))
  const target = targetOn(goal, range.start.format(DAY))
  const expected = expectedBy(goal, target, range, today)
  return { range, value, target, expected, status: statusOf(goal.rule, value, target, expected, countsOn(goal, today)) }
}

export interface PeriodResult {
  range: Range
  value: number | null
  target: GoalTargetDto
  met: boolean
  /** False for a day a daily goal does not count (GO-5). */
  counts: boolean
}

/** Up to `count` periods ending with the current one, oldest first, none before the goal started. */
/**
 * Where a recurring goal's past starts: the day it was created, or (G2) the year of history the screens load, since
 * its source had numbers before the goal existed.
 */
export function historyStart(goal: GoalDto): Dayjs {
  if (goal.source !== 'manual') return dayjs(goal.startsOn).subtract(1, 'year')
  return dayjs(goal.startsOn)
}

export function history(goal: GoalDto, entries: GoalEntryDto[], today: Dayjs, weekStartsOn: WeekStartsOn, count: number): PeriodResult[] {
  const byDay = indexByDay(entries)
  const started = historyStart(goal)
  const out: PeriodResult[] = []
  for (let r = periodRange(goal.period!, today, weekStartsOn); out.length < count && !r.end.isBefore(started); r = previousRange(goal.period!, r, weekStartsOn)) {
    const value = aggregate(goal.kind, entriesIn(byDay, r))
    const target = targetOn(goal, r.start.format(DAY))
    out.push({ range: r, value, target, met: meets(goal.rule, value, target), counts: countsOn(goal, r.start) })
  }
  return out.reverse()
}

/**
 * GO-8: met periods in a row, back from the last closed one, plus the current one when it is already met
 * (not for at-most, which can still break). Days a daily goal does not count are skipped. `best` is the longest
 * such run since the goal started.
 */
export function streaks(goal: GoalDto, entries: GoalEntryDto[], today: Dayjs, weekStartsOn: WeekStartsOn): { current: number; best: number } {
  if (goal.shape !== 'recurring') return { current: 0, best: 0 }
  const byDay = indexByDay(entries)
  const started = historyStart(goal)
  const period = goal.period!
  const judge = (r: Range) => meets(goal.rule, aggregate(goal.kind, entriesIn(byDay, r)), targetOn(goal, r.start.format(DAY)))

  const now = periodRange(period, today, weekStartsOn)
  let run = goal.rule !== 'at-most' && countsOn(goal, today) && judge(now) ? 1 : 0
  let current: number | null = null
  let best = run
  for (let r = previousRange(period, now, weekStartsOn); !r.end.isBefore(started); r = previousRange(period, r, weekStartsOn)) {
    if (!countsOn(goal, r.start)) continue
    if (judge(r)) run++
    else {
      current ??= run
      run = 0
    }
    best = Math.max(best, run)
  }
  return { current: current ?? run, best }
}

export const streak = (goal: GoalDto, entries: GoalEntryDto[], today: Dayjs, weekStartsOn: WeekStartsOn) =>
  streaks(goal, entries, today, weekStartsOn).current

export type ProjectionStatus = 'reached' | 'on-pace' | 'behind' | 'passed' | 'no-trend'

export interface Projection {
  start: number | null
  current: number | null
  target: number
  status: ProjectionStatus
  projectedOn: Dayjs | null
  /** What is left to do per 30 days until the deadline; negative when the value has to go down. */
  perMonth: number | null
  /** The day's value (running total for the sums), oldest first. */
  points: { day: string; value: number }[]
  /** The least-squares line, x in days since the goal started; null with fewer than two days logged. */
  trend: { slope: number; intercept: number } | null
}

/** GO-9, for a goal with a deadline. `entries` are the goal's own. */
export function projection(goal: GoalDto, entries: GoalEntryDto[], today: Dayjs): Projection {
  const target = goal.targets[0].target
  const started = dayjs(goal.startsOn)
  const deadline = dayjs(goal.deadline)
  const sum = isSum(goal.kind)

  const points: { day: string; value: number }[] = []
  let total = 0
  for (const e of [...entries].sort(byTime)) {
    const add = goal.kind === 'check' ? (points.at(-1)?.day === e.occurredOn ? 0 : 1) : e.value
    total = sum ? total + add : e.value
    if (points.at(-1)?.day === e.occurredOn) points.at(-1)!.value = total
    else points.push({ day: e.occurredOn, value: total })
  }

  const start = sum ? 0 : (points[0]?.value ?? null)
  const current = sum ? total : (points.at(-1)?.value ?? null)
  const up = start === null || target >= start
  const daysLeft = deadline.diff(today, 'day')
  const perMonth = current !== null && daysLeft > 0 ? ((target - current) / daysLeft) * 30 : null

  // The sums start from zero on the goal's first day.
  const xy = [...(sum ? [{ x: 0, y: 0 }] : []), ...points.map((p) => ({ x: dayjs(p.day).diff(started, 'day'), y: p.value }))]
  const trend = points.length >= 2 ? leastSquares(xy) : null

  const base = { start, current, target, perMonth, points, trend, projectedOn: null }
  if (current !== null && (up ? current >= target : current <= target)) return { ...base, status: 'reached' }
  if (today.isAfter(deadline)) return { ...base, status: 'passed' }
  if (!trend) return { ...base, status: 'no-trend' }
  if (trend.slope === 0 || (up ? trend.slope < 0 : trend.slope > 0)) return { ...base, status: 'behind' }

  const projectedOn = started.add(Math.ceil((target - trend.intercept) / trend.slope), 'day')
  return { ...base, projectedOn, status: projectedOn.isAfter(deadline) ? 'behind' : 'on-pace' }
}

function leastSquares(points: { x: number; y: number }[]): { slope: number; intercept: number } | null {
  const n = points.length
  const mx = points.reduce((s, p) => s + p.x, 0) / n
  const my = points.reduce((s, p) => s + p.y, 0) / n
  const sxx = points.reduce((s, p) => s + (p.x - mx) ** 2, 0)
  if (sxx === 0) return null
  const slope = points.reduce((s, p) => s + (p.x - mx) * (p.y - my), 0) / sxx
  return { slope, intercept: my - slope * mx }
}

/** The day a target change takes effect from: the first day of the goal's current period (GO-4). */
export function targetFrom(goal: GoalDto, today: Dayjs, weekStartsOn: WeekStartsOn): string {
  return goal.period ? periodRange(goal.period, today, weekStartsOn).start.format(DAY) : goal.startsOn
}

/** The backend's longest entries range (GetEntries.MaxDays), less a day. */
const MAX_DAYS = 366 * 6 - 1

/**
 * The first day to load entries from: a year before the earliest start, so a period that began before the goal
 * (entries can go on any past day, GO-3) is whole, but no further back than the API allows.
 */
// ponytail: loads a goal's whole history (≤ 6 years) for the streak; page by period if it ever gets heavy.
export function entriesFrom(goals: Pick<GoalDto, 'startsOn'>[], today: Dayjs): string {
  const limit = today.subtract(MAX_DAYS, 'day')
  const earliest = goals.reduce((min, g) => (g.startsOn < min ? g.startsOn : min), today.format(DAY))
  const from = dayjs(earliest).subtract(1, 'year')
  return (from.isBefore(limit) ? limit : from).format(DAY)
}

/** Where a goal with a source is seen in Finances (G2). */
export function sourceLink(goal: Pick<GoalDto, 'source' | 'sourceRef'>): string | null {
  if (goal.source === 'budget') return '/finances/budgets'
  if (goal.source === 'contributions') return '/finances/investments'
  if (goal.source === 'balance') return `/finances/accounts/${goal.sourceRef}`
  return null
}

/** How a status reads at a glance, in the budgets' colors: done, on its way, at risk, past it, or nothing to say. */
export type Tone = 'ok' | 'info' | 'warn' | 'bad' | 'neutral'

const TONES: Record<GoalStatus | ProjectionStatus, Tone> = {
  met: 'ok', 'in-range': 'ok', within: 'ok', reached: 'ok',
  'on-pace': 'info',
  behind: 'warn', near: 'warn', 'above-pace': 'warn', 'below-range': 'warn',
  over: 'bad', 'above-range': 'bad', passed: 'bad',
  open: 'neutral', empty: 'neutral', rest: 'neutral', 'no-trend': 'neutral',
  'no-budget': 'neutral', unavailable: 'neutral', missing: 'neutral',
}

export const toneOf = (status: GoalStatus | ProjectionStatus): Tone => TONES[status]

/** Everything the Today panel shows of one goal, worked out once. `entries` are the goal's own. */
export interface GoalState {
  status: GoalStatus | ProjectionStatus
  tone: Tone
  streak: { current: number; best: number }
  progress: PeriodProgress | null
  projection: Projection | null
}

export function evaluate(goal: GoalDto, entries: GoalEntryDto[], today: Dayjs, weekStartsOn: WeekStartsOn): GoalState {
  // GO-14: a source that cannot be read has nothing to judge.
  if (goal.sourceStatus !== 'ok') {
    const status = goal.sourceStatus
    return { status, tone: toneOf(status), streak: { current: 0, best: 0 }, progress: null, projection: null }
  }
  if (goal.shape === 'deadline') {
    const projectionResult = projection(goal, entries, today)
    return { status: projectionResult.status, tone: toneOf(projectionResult.status), streak: { current: 0, best: 0 }, progress: null, projection: projectionResult }
  }
  const progress = currentProgress(goal, entries, today, weekStartsOn)
  if (goal.source === 'budget' && progress.target.target === 0) progress.status = 'no-budget'
  return { status: progress.status, tone: toneOf(progress.status), streak: streaks(goal, entries, today, weekStartsOn), progress, projection: null }
}
