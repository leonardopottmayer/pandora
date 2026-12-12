import type { Point, Rect } from '../geometry'
import type { BoardItem, ItemData } from '../model'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { distanceTo } from './connector/routing'

/** Line widths by size, in board units. */
export const PEN_WIDTHS: Record<string, number> = { s: 2, m: 4, l: 8 }

/** The most points a stroke keeps, as the backend checks. */
const MAX_POINTS = 5000

/** A highlighter's line is this many times as wide as a pen's of the same size, and see-through. */
const HIGHLIGHT_WIDTH = 3
const HIGHLIGHT_ALPHA = 0.4

const widthOf = (data: ItemData): number =>
  (PEN_WIDTHS[String(data.style?.strokeWidth ?? 'm')] ?? PEN_WIDTHS.m) * (data.highlight === true ? HIGHLIGHT_WIDTH : 1)

/** A stroke's points in its own frame (board units, (0, 0) the box's top-left corner). */
export function localPoints(item: BoardItem): Point[] {
  const flat = Array.isArray(item.data.points) ? (item.data.points as number[]) : []
  const points: Point[] = []
  for (let i = 0; i + 1 < flat.length; i += 2) points.push({ x: flat[i] * item.w, y: flat[i + 1] * item.h })
  return points
}

/**
 * A stroke drawn in board units as an item's box and its points relative to it (0 to 1, 4 decimals). The box leaves
 * half the line's width around the points, so a straight line still has a height.
 */
export function strokeBox(points: Point[], width: number): Rect & { points: number[] } {
  const pad = width / 2
  const xs = points.map((p) => p.x)
  const ys = points.map((p) => p.y)
  const x = Math.min(...xs) - pad
  const y = Math.min(...ys) - pad
  const w = Math.max(...xs) + pad - x
  const h = Math.max(...ys) + pad - y
  const round = (n: number) => Math.round(Math.min(1, Math.max(0, n)) * 10000) / 10000
  return { x, y, w, h, points: points.flatMap((p) => [round((p.x - x) / w), round((p.y - y) / h)]) }
}

/** The next point of a stroke being drawn, eased toward the pointer so a shaky hand draws a smooth line. */
export const smoothed = (last: Point | undefined, pointer: Point, weight = 0.5): Point =>
  last ? { x: last.x + (pointer.x - last.x) * weight, y: last.y + (pointer.y - last.y) * weight } : pointer

/** The points that matter within `epsilon` (Ramer–Douglas–Peucker), at most 5,000. */
export function simplified(points: Point[], epsilon: number): Point[] {
  if (points.length <= 2) return points
  const keep = new Uint8Array(points.length)
  keep[0] = keep[points.length - 1] = 1
  const stack: [number, number][] = [[0, points.length - 1]]
  while (stack.length) {
    const [a, b] = stack.pop()!
    let far = -1
    let best = epsilon
    for (let i = a + 1; i < b; i++) {
      const d = distanceTo(points[i], [points[a], points[b]])
      if (d > best) {
        best = d
        far = i
      }
    }
    if (far >= 0) {
      keep[far] = 1
      stack.push([a, far], [far, b])
    }
  }
  const out = points.filter((_, i) => keep[i])
  // ponytail: past the cap, every other point goes; a stroke that long is rare.
  while (out.length > MAX_POINTS) for (let i = out.length - 2; i > 0; i -= 2) out.splice(i, 1)
  return out
}

/** A pen item for these board points, as the store keeps it; `style` is the stroke's, `highlight` a highlighter's. */
export function penItem(base: Pick<BoardItem, 'id' | 'z'>, style: ItemData['style'], points: Point[], highlight = false): BoardItem {
  const extra = highlight ? { highlight: true } : {}
  const { points: normalized, ...box } = strokeBox(points.length > 1 ? points : [points[0], { x: points[0].x + 0.01, y: points[0].y }], widthOf({ style, ...extra }))
  return { ...base, type: 'pen', rotation: 0, ...box, data: { points: normalized, ...extra, style } }
}

export const penType: ItemTypeDefinition = {
  type: 'pen',
  defaultSize: { w: 1, h: 1 },
  create: () => ({ style: { stroke: 'black', strokeWidth: 'm' }, points: [] }),
  draw(item, env) {
    const { ctx } = env
    const width = widthOf(item.data)
    const color = env.host.color(String(item.data.style?.stroke ?? 'black'))
    // Thinner than a pixel on screen: its box's outline is enough.
    if (env.lod && width * env.zoom < 1) {
      ctx.strokeStyle = color
      ctx.lineWidth = 1 / env.zoom
      ctx.strokeRect(0, 0, item.w, item.h)
      return
    }
    const points = localPoints(item)
    if (points.length < 2) return
    ctx.beginPath()
    ctx.moveTo(points[0].x, points[0].y)
    // Through the midpoints, each point a control: a smooth curve from the simplified points.
    for (let i = 1; i < points.length - 1; i++) {
      ctx.quadraticCurveTo(points[i].x, points[i].y, (points[i].x + points[i + 1].x) / 2, (points[i].y + points[i + 1].y) / 2)
    }
    ctx.lineTo(points[points.length - 1].x, points[points.length - 1].y)
    ctx.strokeStyle = color
    ctx.lineWidth = width
    if (item.data.highlight === true) ctx.globalAlpha *= HIGHLIGHT_ALPHA
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'
    ctx.stroke()
  },
  hitTest: (item, local, tolerance) => distanceTo(local, localPoints(item)) <= tolerance + widthOf(item.data) / 2,
  textBox: () => null,
  styles: ['stroke', 'strokeWidth'],
}

export const registerPen = (): void => registerItemType(penType)
