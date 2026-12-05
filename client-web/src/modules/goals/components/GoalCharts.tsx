import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, countsOn, type PeriodResult, type Projection, type Range } from '../lib/goals'
import type { GoalDto, GoalPeriod } from '../models'

// The detail's charts, drawn as plain SVG: one frame (axes, target rule, legend) shared by all of them.

const W = 680
const H = 230
const PAD = { l: 68, r: 56, t: 14, b: 28 }

/** A color at `percent`% over the panel, for the calendar's levels. */
const mix = (color: string, percent: number, over: string) => `color-mix(in srgb, ${color} ${percent}%, ${over})`

function periodLabel(period: GoalPeriod, range: Range): string {
  if (period === 'month') return range.start.format('MM/YY')
  if (period === 'quarter') return `T${Math.floor(range.start.month() / 3) + 1}/${range.start.format('YY')}`
  if (period === 'year') return range.start.format('YYYY')
  return range.start.format('DD/MM')
}

function Legend({ items }: { items: { color: string; label: string; dashed?: boolean; faded?: boolean }[] }) {
  const { token } = theme.useToken()
  return (
    <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-xs" style={{ color: token.colorTextSecondary }}>
      {items.map((i) => (
        <span key={i.label} className="inline-flex items-center gap-1.5">
          <i
            className="inline-block h-2.5 w-2.5 rounded-sm"
            style={i.dashed ? { border: `1.5px dashed ${i.color}` } : { background: i.color, opacity: i.faded ? 0.5 : 1 }}
          />
          {i.label}
        </span>
      ))}
    </div>
  )
}

/** The y axis (three rules with their values) and the target as a labelled dashed rule. */
function YAxis({ max, y, target, targetMax, label, format }: { max: number; y: (v: number) => number; target: number; targetMax?: number | null; label: string; format: (v: number) => string }) {
  const { token } = theme.useToken()
  const text = { fill: token.colorTextTertiary, fontSize: 11 }
  return (
    <>
      {[0, max / 2, max].map((v) => (
        <g key={v}>
          <line x1={PAD.l} x2={W - PAD.r} y1={y(v)} y2={y(v)} stroke={token.colorBorderSecondary} />
          <text x={PAD.l - 8} y={y(v) + 4} textAnchor="end" {...text}>
            {format(v)}
          </text>
        </g>
      ))}
      {[target, ...(targetMax ? [targetMax] : [])].map((v) => (
        <g key={`t${v}`}>
          <line x1={PAD.l} x2={W - PAD.r} y1={y(v)} y2={y(v)} stroke={token.colorTextSecondary} strokeWidth={1.5} strokeDasharray="5 4" />
          <text x={W - PAD.r + 6} y={y(v) + 4} fill={token.colorTextSecondary} fontSize={11} fontWeight={600}>
            {label}
          </text>
        </g>
      ))}
    </>
  )
}

function Frame({ label, children }: { label: string; children: ReactNode }) {
  return (
    <svg viewBox={`0 0 ${W} ${H}`} className="block h-auto w-full" role="img" aria-label={label}>
      {children}
    </svg>
  )
}

function useScale(goal: GoalDto, results: PeriodResult[]) {
  const f = useGoalFormat()
  const target = results.at(-1)?.target ?? goal.targets[0]
  const top = Math.max((target.targetMax ?? target.target) * 1.25, ...results.map((r) => r.value ?? 0)) * 1.05
  const y = (v: number) => H - PAD.b - (v / top) * (H - PAD.t - PAD.b)
  const format = (v: number) => f.amount(goal, goal.kind === 'duration' ? Math.round(v) : Math.round(v * 10) / 10)
  return { target, top, y, format }
}

/** The last periods as bars against the target; the current one faded, as it is still open. */
export function BarsChart({ goal, results, color }: { goal: GoalDto; results: PeriodResult[]; color: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const f = useGoalFormat()
  const { target, top, y, format } = useScale(goal, results)
  const atMost = goal.rule === 'at-most'
  const bw = (W - PAD.l - PAD.r) / Math.max(results.length, 1)
  const gap = Math.min(6, bw * 0.3)
  const every = results.length > 15 ? 5 : 1

  return (
    <>
      <Frame label={t('goals.detail.history')}>
        <YAxis max={top} y={y} target={target.target} targetMax={target.targetMax} label={t(atMost ? 'goals.charts.limit' : 'goals.charts.target')} format={format} />
        {results.map((r, i) => {
          const x = PAD.l + i * bw + gap / 2
          const v = r.value ?? 0
          const current = i === results.length - 1
          const fill = !r.counts ? 'transparent' : atMost ? (r.met ? color : token.colorError) : r.met ? color : token.colorFill
          return (
            <g key={r.range.start.format(DAY)}>
              <rect x={x} y={y(v)} width={bw - gap} height={Math.max(0, H - PAD.b - y(v))} rx={2} fill={fill} opacity={current ? 0.5 : 1}>
                <title>{`${periodLabel(goal.period!, r.range)}: ${r.value === null ? '—' : f.amount(goal, r.value)}`}</title>
              </rect>
              {(results.length - 1 - i) % every === 0 && (
                <text x={x + (bw - gap) / 2} y={H - 8} textAnchor="middle" fill={token.colorTextTertiary} fontSize={11}>
                  {current && goal.period === 'day' ? t('goals.charts.today') : periodLabel(goal.period!, r.range)}
                </text>
              )}
            </g>
          )
        })}
      </Frame>
      <Legend
        items={[
          { color, label: t(atMost ? 'goals.charts.within' : 'goals.charts.met') },
          { color: atMost ? token.colorError : token.colorFill, label: t(atMost ? 'goals.charts.over' : 'goals.charts.missed') },
          { color, label: t('goals.charts.current'), faded: true },
        ]}
      />
    </>
  )
}

/** Each closed period as a thin line, and its moving average (7 days, or 3 periods) in the goal's color. */
export function TrendChart({ goal, results, color }: { goal: GoalDto; results: PeriodResult[]; color: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const closed = results.slice(0, -1).filter((r) => r.counts && r.value !== null)
  const { target, top, y, format } = useScale(goal, closed)
  const k = goal.period === 'day' ? 7 : 3
  if (closed.length < 2) return <p className="py-8 text-center text-sm" style={{ color: token.colorTextTertiary }}>{t('goals.charts.notEnough')}</p>

  const avg = closed.map((_, i) => {
    const window = closed.slice(Math.max(0, i - k + 1), i + 1)
    return window.reduce((s, r) => s + r.value!, 0) / window.length
  })
  const x = (i: number) => PAD.l + (i / (closed.length - 1)) * (W - PAD.l - PAD.r)
  const pts = (vs: number[]) => vs.map((v, i) => `${x(i).toFixed(1)},${y(v).toFixed(1)}`).join(' ')
  const ticks = [...new Set([0, Math.floor((closed.length - 1) / 2), closed.length - 1])]

  return (
    <>
      <Frame label={t('goals.charts.trend')}>
        <YAxis max={top} y={y} target={target.target} targetMax={target.targetMax} label={t(goal.rule === 'at-most' ? 'goals.charts.limit' : 'goals.charts.target')} format={format} />
        <polyline points={pts(closed.map((r) => r.value!))} fill="none" stroke={token.colorTextQuaternary} strokeWidth={1.5} />
        <polyline points={pts(avg)} fill="none" stroke={color} strokeWidth={2.5} strokeLinejoin="round" strokeLinecap="round" />
        <circle cx={x(avg.length - 1)} cy={y(avg.at(-1)!)} r={4} fill={token.colorBgContainer} stroke={color} strokeWidth={2.5} />
        {ticks.map((i) => (
          <text key={i} x={x(i)} y={H - 8} textAnchor="middle" fill={token.colorTextTertiary} fontSize={11}>
            {periodLabel(goal.period!, closed[i].range)}
          </text>
        ))}
      </Frame>
      <Legend
        items={[
          { color, label: t(`goals.charts.average.${goal.period === 'day' ? 'day' : 'period'}`, { count: k }) },
          { color: token.colorTextQuaternary, label: t(`goals.charts.each.${goal.period}`) },
        ]}
      />
    </>
  )
}

/** A daily goal's last 18 weeks, a square a day, stronger the closer it got to the target. */
export function Heatmap({ goal, results, today, weekStartsOn, color }: { goal: GoalDto; results: PeriodResult[]; today: Dayjs; weekStartsOn: 'sunday' | 'monday'; color: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const f = useGoalFormat()
  const byDay = new Map(results.map((r) => [r.range.start.format(DAY), r]))
  const offset = (today.day() - (weekStartsOn === 'monday' ? 1 : 0) + 7) % 7
  const first = today.subtract(offset + 7 * 17, 'day')
  const panel = token.colorBgContainer
  const wd = (i: number) => (first.add(i, 'day').day() + 6) % 7

  function cell(day: Dayjs) {
    const r = byDay.get(day.format(DAY))
    if (!r || day.isAfter(today)) return { border: `1px dashed ${token.colorBorderSecondary}` }
    if (!countsOn(goal, day)) return { border: `1px dashed ${token.colorBorder}` }
    if (r.met) return { background: color }
    const ratio = goal.rule === 'at-least' && r.value !== null ? r.value / r.target.target : (r.value ?? 0) > 0 ? 0.5 : 0
    if (ratio >= 0.75) return { background: mix(color, 55, panel) }
    if (ratio > 0) return { background: mix(color, 28, panel) }
    return { background: token.colorFillSecondary }
  }

  return (
    <>
      <div className="flex gap-1.5 overflow-x-auto">
        <div className="grid grid-rows-7 gap-[3px] text-[10px] leading-[14px]" style={{ color: token.colorTextTertiary }}>
          {Array.from({ length: 7 }, (_, i) => (
            <span key={i}>{i % 2 === 0 ? t(`goals.wd.${wd(i)}`) : ''}</span>
          ))}
        </div>
        <div className="grid w-max grid-flow-col grid-rows-7 gap-[3px]">
          {Array.from({ length: 7 * 18 }, (_, i) => first.add(i, 'day')).map((day) => {
            const r = byDay.get(day.format(DAY))
            return (
              <span
                key={day.format(DAY)}
                title={`${day.format('DD/MM')}: ${r?.value == null ? t('goals.charts.nothing') : f.amount(goal, r.value)}`}
                className="h-3.5 w-3.5 rounded-[3px]"
                style={cell(day)}
              />
            )
          })}
        </div>
      </div>
      <Legend
        items={[
          { color: token.colorFillSecondary, label: t('goals.charts.nothing') },
          { color: mix(color, 28, panel), label: t('goals.charts.below75') },
          { color: mix(color, 55, panel), label: t('goals.charts.from75') },
          { color, label: t('goals.charts.met') },
        ]}
      />
    </>
  )
}

/** The way to a deadline: what was logged, the projection at the current pace, the target and the deadline. */
export function DeadlineChart({ goal, projection: p, color }: { goal: GoalDto; projection: Projection; color: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const f = useGoalFormat()
  if (p.points.length === 0) return <p className="py-8 text-center text-sm" style={{ color: token.colorTextTertiary }}>{t('goals.detail.noEntries')}</p>

  const deadline = dayjs(goal.deadline)
  const start = dayjs(p.points[0].day).isBefore(dayjs(goal.startsOn)) ? dayjs(p.points[0].day) : dayjs(goal.startsOn)
  const last = p.points.at(-1)!
  const endDay = (p.projectedOn && p.projectedOn.isAfter(deadline) ? p.projectedOn : deadline).add(20, 'day')
  const span = Math.max(1, endDay.diff(start, 'day'))
  const ys = [...p.points.map((pt) => pt.value), p.target]
  const lo0 = Math.min(...ys)
  const hi0 = Math.max(...ys)
  const pad = (hi0 - lo0 || 1) * 0.12
  const lo = lo0 - pad
  const hi = hi0 + pad
  const x = (d: Dayjs) => PAD.l + (d.diff(start, 'day') / span) * (W - PAD.l - PAD.r)
  const y = (v: number) => H - PAD.b - ((v - lo) / (hi - lo)) * (H - PAD.t - PAD.b)
  const pts = p.points.map((pt) => `${x(dayjs(pt.day)).toFixed(1)},${y(pt.value).toFixed(1)}`)
  const base = H - PAD.b
  const months = Math.max(1, Math.ceil(span / 30 / 6))
  const ticks: Dayjs[] = []
  for (let d = start.startOf('month').add(1, 'month'); d.isBefore(endDay); d = d.add(months, 'month')) ticks.push(d)
  const text = { fill: token.colorTextTertiary, fontSize: 11 }

  return (
    <>
      <Frame label={t('goals.charts.evolution')}>
        {[lo0, (lo0 + hi0) / 2, hi0].map((v) => (
          <g key={v}>
            <line x1={PAD.l} x2={W - PAD.r} y1={y(v)} y2={y(v)} stroke={token.colorBorderSecondary} />
            <text x={PAD.l - 8} y={y(v) + 4} textAnchor="end" {...text}>
              {f.amount(goal, Math.round(v * 10) / 10)}
            </text>
          </g>
        ))}
        <line x1={PAD.l} x2={W - PAD.r} y1={y(p.target)} y2={y(p.target)} stroke={token.colorTextSecondary} strokeWidth={1.5} strokeDasharray="5 4" />
        <text x={W - PAD.r + 6} y={y(p.target) + 4} fill={token.colorTextSecondary} fontSize={11} fontWeight={600}>
          {t('goals.charts.target')}
        </text>
        <line x1={x(deadline)} x2={x(deadline)} y1={PAD.t} y2={base} stroke={token.colorError} strokeWidth={1.5} strokeDasharray="2 3" />
        <text x={x(deadline) - 4} y={PAD.t + 10} textAnchor="end" fill={token.colorError} fontSize={11}>
          {t('goals.charts.deadline')}
        </text>
        <polygon points={`${x(dayjs(p.points[0].day))},${base} ${pts.join(' ')} ${x(dayjs(last.day))},${base}`} fill={mix(color, 12, 'transparent')} />
        <polyline points={pts.join(' ')} fill="none" stroke={color} strokeWidth={2.5} strokeLinejoin="round" strokeLinecap="round" />
        {p.projectedOn && (
          <>
            <line x1={x(dayjs(last.day))} y1={y(last.value)} x2={x(p.projectedOn)} y2={y(p.target)} stroke={color} strokeWidth={2} strokeDasharray="3 4" />
            <circle cx={x(p.projectedOn)} cy={y(p.target)} r={4} fill={token.colorBgContainer} stroke={color} strokeWidth={2} />
          </>
        )}
        <circle cx={x(dayjs(last.day))} cy={y(last.value)} r={4} fill={token.colorBgContainer} stroke={color} strokeWidth={2.5} />
        {ticks.map((d) => (
          <text key={d.format(DAY)} x={x(d)} y={H - 8} textAnchor="middle" {...text}>
            {f.monthYear(d)}
          </text>
        ))}
      </Frame>
      <Legend
        items={[
          { color, label: t('goals.charts.logged') },
          { color, label: t('goals.charts.atPace'), dashed: true },
          { color: token.colorError, label: t('goals.charts.deadline') },
        ]}
      />
    </>
  )
}
