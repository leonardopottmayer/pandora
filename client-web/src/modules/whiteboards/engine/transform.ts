import { center, rotate, toLocal, type Point } from './geometry'
import type { BoardItem } from './model'

export const MIN_SIZE = 8

export type Handle = 'nw' | 'n' | 'ne' | 'e' | 'se' | 's' | 'sw' | 'w' | 'rotate'

/** Where each handle sits as a fraction of the item's width and height (before rotation). */
export const HANDLE_SPOTS: Record<Exclude<Handle, 'rotate'>, [number, number]> = {
  nw: [0, 0], n: [0.5, 0], ne: [1, 0], e: [1, 0.5], se: [1, 1], s: [0.5, 1], sw: [0, 1], w: [0, 0.5],
}

type Box = Pick<BoardItem, 'x' | 'y' | 'w' | 'h' | 'rotation'>

/**
 * The item's new box when a resize handle is dragged to `pointer` (board units). Works in the item's own frame, so
 * a rotated item resizes along its sides; the opposite side or corner stays put. `keepRatio` scales both sides.
 */
export function resize(original: Box, handle: Exclude<Handle, 'rotate'>, pointer: Point, keepRatio: boolean): Box {
  const [fx, fy] = HANDLE_SPOTS[handle]
  const p = toLocal(original, pointer)
  let left = 0
  let top = 0
  let right = original.w
  let bottom = original.h
  if (fx === 0) left = Math.min(p.x, right - MIN_SIZE)
  if (fx === 1) right = Math.max(p.x, left + MIN_SIZE)
  if (fy === 0) top = Math.min(p.y, bottom - MIN_SIZE)
  if (fy === 1) bottom = Math.max(p.y, top + MIN_SIZE)

  if (keepRatio && fx !== 0.5 && fy !== 0.5) {
    const scale = Math.max((right - left) / original.w, (bottom - top) / original.h)
    const w = original.w * scale
    const h = original.h * scale
    if (fx === 0) left = right - w
    else right = left + w
    if (fy === 0) top = bottom - h
    else bottom = top + h
  }

  // Back to the board: the new box's center, rotated around the old center like the rest of the item.
  const w = right - left
  const h = bottom - top
  const c = rotate({ x: original.x + left + w / 2, y: original.y + top + h / 2 }, center(original), original.rotation)
  return { x: c.x - w / 2, y: c.y - h / 2, w, h, rotation: original.rotation }
}

/** The rotation (degrees, 0 up to 360) that points the item's top at `pointer`; `snap` rounds to 15°. */
export function rotation(original: Box, pointer: Point, snap: boolean): number {
  const c = center(original)
  let degrees = (Math.atan2(pointer.y - c.y, pointer.x - c.x) * 180) / Math.PI + 90
  if (snap) degrees = Math.round(degrees / 15) * 15
  return ((degrees % 360) + 360) % 360
}
