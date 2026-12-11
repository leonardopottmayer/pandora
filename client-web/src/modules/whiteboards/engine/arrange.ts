import { intersects, union, type Rect } from './geometry'
import type { BoardItem } from './model'

export type AlignWay = 'left' | 'center' | 'right' | 'top' | 'middle' | 'bottom'
export type DistributeWay = 'horizontal' | 'vertical'

export interface Shift {
  dx: number
  dy: number
}

/** How far to move each box so they line up on one side or center of the box around them all. */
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
 * further. `all` is every item, bottom to top. Empty when nothing it overlaps is on that side.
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
