export interface Point {
  x: number
  y: number
}

export interface Rect {
  x: number
  y: number
  w: number
  h: number
}

interface Placed extends Rect {
  rotation: number
}

const RAD = Math.PI / 180

export const center = (r: Rect): Point => ({ x: r.x + r.w / 2, y: r.y + r.h / 2 })

export function rotate(p: Point, around: Point, degrees: number): Point {
  if (!degrees) return p
  const a = degrees * RAD
  const cos = Math.cos(a)
  const sin = Math.sin(a)
  const dx = p.x - around.x
  const dy = p.y - around.y
  return { x: around.x + dx * cos - dy * sin, y: around.y + dx * sin + dy * cos }
}

/** The four corners of an item, rotated around its center. */
export function corners(item: Placed): Point[] {
  const c = center(item)
  return [
    { x: item.x, y: item.y },
    { x: item.x + item.w, y: item.y },
    { x: item.x + item.w, y: item.y + item.h },
    { x: item.x, y: item.y + item.h },
  ].map((p) => rotate(p, c, item.rotation))
}

/** The axis-aligned box around an item, rotation included. */
export function bounds(item: Placed): Rect {
  if (!item.rotation) return { x: item.x, y: item.y, w: item.w, h: item.h }
  const pts = corners(item)
  const xs = pts.map((p) => p.x)
  const ys = pts.map((p) => p.y)
  const x = Math.min(...xs)
  const y = Math.min(...ys)
  return { x, y, w: Math.max(...xs) - x, h: Math.max(...ys) - y }
}

/** A board point in the item's own frame: (0, 0) its top-left corner, before rotation. */
export function toLocal(item: Placed, p: Point): Point {
  const local = rotate(p, center(item), -item.rotation)
  return { x: local.x - item.x, y: local.y - item.y }
}

export function union(rects: Rect[]): Rect | null {
  if (rects.length === 0) return null
  let x1 = Infinity
  let y1 = Infinity
  let x2 = -Infinity
  let y2 = -Infinity
  for (const r of rects) {
    x1 = Math.min(x1, r.x)
    y1 = Math.min(y1, r.y)
    x2 = Math.max(x2, r.x + r.w)
    y2 = Math.max(y2, r.y + r.h)
  }
  return { x: x1, y: y1, w: x2 - x1, h: y2 - y1 }
}

export const intersects = (a: Rect, b: Rect): boolean =>
  a.x <= b.x + b.w && b.x <= a.x + a.w && a.y <= b.y + b.h && b.y <= a.y + a.h

export const contains = (outer: Rect, inner: Rect): boolean =>
  inner.x >= outer.x && inner.y >= outer.y && inner.x + inner.w <= outer.x + outer.w && inner.y + inner.h <= outer.y + outer.h

/** The rectangle between two points, whatever their order. */
export const rectFrom = (a: Point, b: Point): Rect => ({
  x: Math.min(a.x, b.x),
  y: Math.min(a.y, b.y),
  w: Math.abs(a.x - b.x),
  h: Math.abs(a.y - b.y),
})
