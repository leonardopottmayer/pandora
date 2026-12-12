import type { Rect } from './geometry'
import type { BoardItem } from './model'

/**
 * Frames in presenting order: by `data.order`, then `z` for ties; frames without one come after, by position, top to
 * bottom and, on the same row (overlapping heights), left to right.
 */
export function presentOrder(frames: BoardItem[]): BoardItem[] {
  const order = (f: BoardItem) => f.data.order
  const ordered = frames.filter((f) => typeof order(f) === 'number').sort((a, b) => (order(a) as number) - (order(b) as number) || a.z - b.z)
  const rest = frames
    .filter((f) => typeof order(f) !== 'number')
    .sort((a, b) => (a.y + a.h <= b.y || b.y + b.h <= a.y ? a.y - b.y : a.x - b.x || a.y - b.y))
  return [...ordered, ...rest]
}

/** The view that shows a frame whole and as big as fits, centered, with a small border (any zoom). */
export function frameView(frame: Rect, width: number, height: number, border = 0.03): { x: number; y: number; zoom: number } {
  const zoom = Math.min(width / frame.w, height / frame.h) * (1 - border * 2)
  return { zoom, x: frame.x + frame.w / 2 - width / 2 / zoom, y: frame.y + frame.h / 2 - height / 2 / zoom }
}
