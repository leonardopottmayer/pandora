import { theme } from 'antd'
import dayjs from 'dayjs'
import type { Projection } from '../lib/goals'

/** A deadline goal's way so far, from its first entry to its last, with the target as a dashed rule. */
export function Sparkline({ projection: p, color }: { projection: Projection; color: string }) {
  const { token } = theme.useToken()
  if (p.points.length < 2) return null
  const W = 240
  const H = 36
  const first = dayjs(p.points[0].day)
  const span = Math.max(1, dayjs(p.points.at(-1)!.day).diff(first, 'day'))
  const ys = [...p.points.map((pt) => pt.value), p.target]
  const lo = Math.min(...ys)
  const hi = Math.max(...ys)
  const x = (day: string) => (dayjs(day).diff(first, 'day') / span) * (W - 4) + 2
  const y = (v: number) => H - 3 - ((v - lo) / (hi - lo || 1)) * (H - 6)
  return (
    <svg viewBox={`0 0 ${W} ${H}`} preserveAspectRatio="none" aria-hidden className="mt-2 block h-9 w-full">
      <line x1={2} x2={W - 2} y1={y(p.target)} y2={y(p.target)} stroke={token.colorTextTertiary} strokeDasharray="3 3" vectorEffect="non-scaling-stroke" />
      <polyline
        points={p.points.map((pt) => `${x(pt.day).toFixed(1)},${y(pt.value).toFixed(1)}`).join(' ')}
        fill="none"
        stroke={color}
        strokeWidth={2}
        vectorEffect="non-scaling-stroke"
      />
    </svg>
  )
}
