import { intersects, union, type Rect } from '../geometry'
import type { BoardItem } from '../model'

export type AlignWay = 'left' | 'center' | 'right' | 'top' | 'middle' | 'bottom'
export type DistributeWay = 'horizontal' | 'vertical'

export interface Shift {
  dx: number
  dy: number
}

/** How far to move each box so they line up on one side or center of the box around them all (spec Q4). */
export function align(boxes: Map<string, Rect>, way: AlignWay): Map<string, Shift> {
  const all = union([...boxes.values()])!
  const moves = new Map<string, Shift>()
  for (const [id, b] of boxes) {
    const dx = way === 'left' ? all.x - b.x : way === 'center' ? all.x + all.w / 2 - (b.x + b.w / 2) : way === 'right' ? all.x + all.w - (b.x + b.w) : 0
    const dy = way === 'top' ? all.y - b.y : way === 'middle' ? all.y + all.h / 2 - (b.y + b.h / 2) : way === 'bottom' ? all.y + all.h - (b.y + b.h) : 0
    moves.set(id, { dx, dy })
  }
  return moves
}

/** Equal gaps between neighbours along one axis; the first and last stay where they are. */
export function distribute(boxes: Map<string, Rect>, way: DistributeWay): Map<string, Shift> {
  const across = way === 'horizontal'
  const order = [...boxes].sort(([, a], [, b]) => (across ? a.x - b.x : a.y - b.y))
  const all = union([...boxes.values()])!
  const used = order.reduce((sum, [, b]) => sum + (across ? b.w : b.h), 0)
  const gap = ((across ? all.w : all.h) - used) / (order.length - 1)
  let at = across ? all.x : all.y
  const moves = new Map<string, Shift>()
  for (const [id, b] of order) {
    moves.set(id, across ? { dx: at - b.x, dy: 0 } : { dx: 0, dy: at - b.y })
    at += (across ? b.w : b.h) + gap
  }
  return moves
}

/**
 * New z values that move a block of items one step up or down: past the nearest item it overlaps on that side, and no
 * further (spec Q4). `all` is every item, bottom to top. Empty when nothing it overlaps is on that side.
 */
export function stepOrder(all: BoardItem[], block: Set<string>, boxOf: (id: string) => Rect, up: boolean): Map<string, number> {
  const mine = all.filter((item) => block.has(item.id))
  const others = all.filter((item) => !block.has(item.id))
  const box = union(mine.map((item) => boxOf(item.id)))
  if (!box) return new Map()
  const edge = up ? mine[mine.length - 1].z : mine[0].z
  const passed = up
    ? others.find((item) => item.z > edge && intersects(boxOf(item.id), box))
    : [...others].reverse().find((item) => item.z < edge && intersects(boxOf(item.id), box))
  if (!passed) return new Map()
  // The next item beyond the one passed bounds the room the block lands in.
  const beyond = up ? others.find((item) => item.z > passed.z) : [...others].reverse().find((item) => item.z < passed.z)
  const n = mine.length
  const room = beyond ? Math.abs(beyond.z - passed.z) : n + 1
  const step = room / (n + 1)
  return new Map(mine.map((item, i) => [item.id, up ? passed.z + (i + 1) * step : passed.z - (n - i) * step]))
}

/** A guide line to draw while snapping, in board units. */
export interface Guide {
  x1: number
  y1: number
  x2: number
  y2: number
}

const lines = (r: Rect, across: boolean): number[] => (across ? [r.x, r.x + r.w / 2, r.x + r.w] : [r.y, r.y + r.h / 2, r.y + r.h])

/**
 * The shift that brings a moving box's edges or center onto the nearest edge or center of another box, per axis,
 * within `tolerance` (spec Q4), and the guides that show it.
 */
export function snap(moving: Rect, others: Rect[], tolerance: number): Shift & { guides: Guide[] } {
  const best = (across: boolean) => {
    let found: { delta: number; at: number } | null = null
    for (const other of others)
      for (const target of lines(other, across))
        for (const own of lines(moving, across)) {
          const delta = target - own
          if (Math.abs(delta) <= tolerance && (!found || Math.abs(delta) < Math.abs(found.delta))) found = { delta, at: target }
        }
    return found
  }
  const x = best(true)
  const y = best(false)
  const moved = { ...moving, x: moving.x + (x?.delta ?? 0), y: moving.y + (y?.delta ?? 0) }
  const guides: Guide[] = []
  const on = (at: number, across: boolean) => others.filter((o) => lines(o, across).some((l) => Math.abs(l - at) < 1e-6))
  if (x) {
    const span = union([moved, ...on(x.at, true)])!
    guides.push({ x1: x.at, y1: span.y, x2: x.at, y2: span.y + span.h })
  }
  if (y) {
    const span = union([moved, ...on(y.at, false)])!
    guides.push({ x1: span.x, y1: y.at, x2: span.x + span.w, y2: y.at })
  }
  return { dx: x?.delta ?? 0, dy: y?.delta ?? 0, guides }
}
