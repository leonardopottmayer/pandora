import type { Point, Rect } from '../geometry'
import type { BoardItem } from '../model'
import type { ShapeDefinition, Side } from '../registry'

/** A text box inset by fractions of the size. */
export const pad = (w: number, h: number, fx: number, fy: number): Rect => ({ x: w * fx, y: h * fy, w: w * (1 - 2 * fx), h: h * (1 - 2 * fy) })

/** Where the text of a small shape goes: a band under it, wider than it (BPMN events and gateways, the UML actor). */
export const under = (w: number, h: number): Rect => ({ x: -50, y: h + 4, w: w + 100, h: 40 })

export const inBox = (w: number, h: number, x: number, y: number): boolean => x >= 0 && y >= 0 && x <= w && y <= h

export const inEllipse = (w: number, h: number, x: number, y: number): boolean =>
  ((x - w / 2) / (w / 2)) ** 2 + ((y - h / 2) / (h / 2)) ** 2 <= 1

/** Inside a rectangle whose corners are rounded by `r`. */
export function inRounded(w: number, h: number, r: number, x: number, y: number): boolean {
  if (!inBox(w, h, x, y)) return false
  const rr = Math.min(r, w / 2, h / 2)
  const cx = Math.min(Math.max(x, rr), w - rr)
  const cy = Math.min(Math.max(y, rr), h - rr)
  return (x - cx) ** 2 + (y - cy) ** 2 <= rr * rr
}

/** Inside a polygon (even-odd ray casting). */
export function inPolygon(points: Point[], x: number, y: number): boolean {
  let inside = false
  for (let i = 0, j = points.length - 1; i < points.length; j = i++) {
    const a = points[i]
    const b = points[j]
    if (a.y > y !== b.y > y && x < ((b.x - a.x) * (y - a.y)) / (b.y - a.y) + a.x) inside = !inside
  }
  return inside
}

/** A polygon's outline and inside from its corners for a size. */
export function polygon(corners: (w: number, h: number) => [number, number][]): Pick<ShapeDefinition, 'outline' | 'contains'> {
  return {
    outline: (p, w, h) => {
      corners(w, h).forEach(([x, y], i) => (i ? p.lineTo(x, y) : p.moveTo(x, y)))
      p.closePath()
    },
    contains: (w, h, x, y) => inPolygon(corners(w, h).map(([px, py]) => ({ x: px, y: py })), x, y),
  }
}

/** A polygon from corners given as fractions of the size. */
export const fractions = (corners: [number, number][]) => polygon((w, h) => corners.map(([fx, fy]) => [fx * w, fy * h]))

export const ellipse: Pick<ShapeDefinition, 'outline' | 'contains'> = {
  outline: (p, w, h) => p.ellipse(w / 2, h / 2, w / 2, h / 2, 0, 0, Math.PI * 2),
  contains: inEllipse,
}

export const diamond = fractions([[0.5, 0], [1, 0.5], [0.5, 1], [0, 0.5]])

/** A rounded rectangle with corners of `radius` (or a function of the size). */
export function rounded(radius: number | ((w: number, h: number) => number)): Pick<ShapeDefinition, 'outline' | 'contains'> {
  const r = (w: number, h: number) => Math.min(typeof radius === 'number' ? radius : radius(w, h), w / 2, h / 2)
  return {
    outline: (p, w, h) => p.roundRect(0, 0, w, h, r(w, h)),
    contains: (w, h, x, y) => inRounded(w, h, r(w, h), x, y),
  }
}

export const rectangle: Pick<ShapeDefinition, 'outline' | 'contains'> = {
  outline: (p, w, h) => p.rect(0, 0, w, h),
  contains: inBox,
}

/** Anchors at given points for each side. */
export const anchorsAt =
  (at: (w: number, h: number) => Record<Side, [number, number]>) =>
  (w: number, h: number): Record<Side, Point> => {
    const a = at(w, h)
    return { top: { x: a.top[0], y: a.top[1] }, right: { x: a.right[0], y: a.right[1] }, bottom: { x: a.bottom[0], y: a.bottom[1] }, left: { x: a.left[0], y: a.left[1] } }
  }

/** A straight line inside a shape. */
export function line(ctx: CanvasRenderingContext2D, ...points: [number, number][]): void {
  ctx.beginPath()
  points.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)))
  ctx.stroke()
}

/** A circle inside a shape, stroked or filled. */
export function circle(ctx: CanvasRenderingContext2D, x: number, y: number, r: number, filled = false): void {
  ctx.beginPath()
  ctx.moveTo(x + r, y)
  ctx.arc(x, y, r, 0, Math.PI * 2)
  if (filled) ctx.fill()
  else ctx.stroke()
}

/** A header band's height for compartment shapes (a UML class, an ER entity). */
export const HEADER = 36

/**
 * Where a shape's compartments go: the header, then the rest shared between the sections by their lines (at least
 * one each), so a class with three attributes and one method gives the attributes three quarters.
 */
export function compartments(keys: string[], header = HEADER) {
  const edges = (h: number, lines: Record<string, number> = {}) => {
    const top = Math.min(header, h / 2)
    const weights = keys.map((k) => Math.max(1, lines[k] ?? 1))
    const total = weights.reduce((a, b) => a + b, 0)
    const at = [top]
    for (const wgt of weights) at.push(at[at.length - 1] + ((h - top) * wgt) / total)
    return at
  }
  return {
    textBox: (w: number, h: number): Rect => ({ x: 6, y: 0, w: Math.max(1, w - 12), h: Math.min(header, h / 2) }),
    sections: keys.map((key, i) => ({
      key,
      box: (w: number, h: number, lines?: Record<string, number>): Rect => {
        const at = edges(h, lines)
        return { x: 8, y: at[i] + 3, w: Math.max(1, w - 16), h: Math.max(1, at[i + 1] - at[i] - 6) }
      },
    })),
    /** The lines between the compartments. */
    dividers(ctx: CanvasRenderingContext2D, w: number, h: number, lines?: Record<string, number>) {
      edges(h, lines).slice(0, -1).forEach((y) => line(ctx, [0, y], [w, y]))
    },
  }
}


/** How many lines each section's text has: its paragraphs, a list's items each. */
export function sectionLines(item: BoardItem): Record<string, number> {
  const sections = (item.sections ?? {}) as Record<string, { content?: unknown[] }[]>
  return Object.fromEntries(
    Object.entries(sections).map(([key, blocks]) => [key, Array.isArray(blocks) ? blocks.reduce((n, b) => n + (/List$/i.test(String((b as { type?: string }).type)) ? (b.content?.length ?? 1) : 1), 0) : 1]),
  )
}
