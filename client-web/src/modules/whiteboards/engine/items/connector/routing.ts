import { bounds, center, rotate, toLocal, type Point, type Rect } from '../../geometry'
import type { BoardItem } from '../../model'
import { itemType, shapeOf, type Side } from '../../registry'

export type Anchor = 'auto' | Side
export type Routing = 'straight' | 'curved' | 'elbow'

/** One end of a connector (spec Q3): attached to an item, or a free point. */
export type ConnectorEnd = { item: string; anchor?: Anchor } | { x: number; y: number }

/** Where a line leaves an end: the point, and the outward direction when it leaves an item's side. */
export interface Port {
  point: Point
  dir: Point | null
}

/** A connector's path in board units: `line` for drawing straight runs, hit-testing and length; `curve` for curves. */
export interface Route {
  line: Point[]
  /** A cubic curve's four points, when the routing is curved. */
  curve: [Point, Point, Point, Point] | null
  /** The direction the line arrives at each end, pointing out of the line (for arrowheads). */
  startDir: Point
  endDir: Point
}

/** How far an elbow leaves an item before it turns, in board units. */
export const ELBOW_GAP = 24
const BEND_COST = 30
const CURVE_SAMPLES = 24
/** Samples of each stretch of a curve bent through waypoints. */
const BENT_SAMPLES = 12

const SIDES: Record<Side, Point> = { top: { x: 0, y: -1 }, right: { x: 1, y: 0 }, bottom: { x: 0, y: 1 }, left: { x: -1, y: 0 } }

const add = (a: Point, b: Point): Point => ({ x: a.x + b.x, y: a.y + b.y })
const sub = (a: Point, b: Point): Point => ({ x: a.x - b.x, y: a.y - b.y })
const mul = (a: Point, k: number): Point => ({ x: a.x * k, y: a.y * k })
const dist = (a: Point, b: Point): number => Math.hypot(a.x - b.x, a.y - b.y)

function unit(v: Point): Point {
  const length = Math.hypot(v.x, v.y)
  return length ? { x: v.x / length, y: v.y / length } : { x: 1, y: 0 }
}

/** The axis direction closest to `v`. */
function axis(v: Point): Point {
  return Math.abs(v.x) >= Math.abs(v.y) ? { x: Math.sign(v.x) || 1, y: 0 } : { x: 0, y: Math.sign(v.y) || 1 }
}

export const isAttached = (end: ConnectorEnd): end is { item: string; anchor?: Anchor } => 'item' in end

/** A connector's bends (W2 D2): the board points its line passes through, in order. */
export function waypointsOf(item: BoardItem): Point[] {
  const flat = item.waypoints
  if (!Array.isArray(flat)) return []
  const out: Point[] = []
  for (let i = 0; i + 1 < flat.length; i += 2) out.push({ x: flat[i] as number, y: flat[i + 1] as number })
  return out
}

/** Bends as stored: a flat list, or undefined (the field left out) when there are none. */
export const flatWaypoints = (points: Point[]): number[] | undefined =>
  points.length ? points.flatMap((p) => [Math.round(p.x * 100) / 100, Math.round(p.y * 100) / 100]) : undefined

/** The middle of each side of an item (the shape's own spots when it has them), and their outward directions. */
export function sidePort(item: BoardItem, side: Side): Port {
  const local = shapeOf(item.shape)?.anchors?.(item.w, item.h)[side] ?? {
    x: side === 'left' ? 0 : side === 'right' ? item.w : item.w / 2,
    y: side === 'top' ? 0 : side === 'bottom' ? item.h : item.h / 2,
  }
  const c = center(item)
  return {
    point: rotate({ x: item.x + local.x, y: item.y + local.y }, c, item.rotation),
    dir: rotate(SIDES[side], { x: 0, y: 0 }, item.rotation),
  }
}

/** The side of an item that faces a point, in the item's own frame (rotation included). */
export function facingSide(item: BoardItem, toward: Point): Side {
  const p = toLocal(item, toward)
  const dx = (p.x - item.w / 2) / item.w
  const dy = (p.y - item.h / 2) / item.h
  if (Math.abs(dx) >= Math.abs(dy)) return dx >= 0 ? 'right' : 'left'
  return dy >= 0 ? 'bottom' : 'top'
}

/** Where the line from the item's center toward a point leaves its outline (found by halving, through its hit test). */
export function outlinePort(item: BoardItem, toward: Point): Port {
  const c = center(item)
  const dir = unit(sub(toward, c))
  const definition = itemType(item.type)
  let inside = 0
  let outside = item.w + item.h
  for (let i = 0; i < 20; i++) {
    const mid = (inside + outside) / 2
    const p = add(c, mul(dir, mid))
    if (definition.hitTest(item, toLocal(item, p), 0)) inside = mid
    else outside = mid
  }
  return { point: add(c, mul(dir, outside)), dir }
}

/** A point that stands for an end before its exact spot is known: the item's center, or the free point. */
export function reference(end: ConnectorEnd, find: (id: string) => BoardItem | undefined): Point | null {
  if (!isAttached(end)) return { x: end.x, y: end.y }
  const item = find(end.item)
  return item ? center(item) : null
}

/** The exact spot of an end; null when its item is not on the board. */
export function port(end: ConnectorEnd, toward: Point, routing: Routing, find: (id: string) => BoardItem | undefined): Port | null {
  if (!isAttached(end)) return { point: { x: end.x, y: end.y }, dir: null }
  const item = find(end.item)
  if (!item) return null
  const anchor = end.anchor ?? 'auto'
  if (anchor !== 'auto') return sidePort(item, anchor)
  return routing === 'elbow' ? sidePort(item, facingSide(item, toward)) : outlinePort(item, toward)
}

/**
 * The path between two ports. `boxes` are the end items' boxes, which an elbow goes around; `via` the connector's
 * waypoints, which the path passes through instead (W2 D3).
 */
export function route(a: Port, b: Port, routing: Routing, boxes: Rect[], via: Point[] = []): Route {
  if (via.length) {
    const line = routing === 'elbow' ? elbowThrough(a, b, via) : routing === 'curved' ? smoothThrough(a, b, via) : [a.point, ...via, b.point]
    return { line, curve: null, startDir: unit(sub(line[0], line[1])), endDir: unit(sub(line[line.length - 1], line[line.length - 2])) }
  }
  if (routing === 'curved') return curved(a, b)
  const line = routing === 'elbow' ? elbow(a, b, boxes) : [a.point, b.point]
  return { line, curve: null, startDir: unit(sub(line[0], line[1])), endDir: unit(sub(line[line.length - 1], line[line.length - 2])) }
}

function curved(a: Port, b: Port): Route {
  const k = Math.max(30, dist(a.point, b.point) * 0.4)
  const c1 = add(a.point, mul(a.dir ?? unit(sub(b.point, a.point)), k))
  const c2 = add(b.point, mul(b.dir ?? unit(sub(a.point, b.point)), k))
  const curve: [Point, Point, Point, Point] = [a.point, c1, c2, b.point]
  const line: Point[] = []
  for (let i = 0; i <= CURVE_SAMPLES; i++) line.push(bezier(curve, i / CURVE_SAMPLES))
  return { line, curve, startDir: unit(sub(a.point, c1)), endDir: unit(sub(b.point, c2)) }
}

function bezier([p0, p1, p2, p3]: [Point, Point, Point, Point], t: number): Point {
  const u = 1 - t
  return {
    x: u * u * u * p0.x + 3 * u * u * t * p1.x + 3 * u * t * t * p2.x + t * t * t * p3.x,
    y: u * u * u * p0.y + 3 * u * u * t * p1.y + 3 * u * t * t * p2.y + t * t * t * p3.y,
  }
}

/**
 * Horizontal and vertical runs from `a` to `b`: leave each end along its side by {@link ELBOW_GAP}, then try the
 * three-run paths through a few vertical and horizontal lanes (between the ends, past either box) and keep the
 * shortest with the fewest bends that does not cross either box. Other items are not avoided (spec Q3).
 */
export function elbow(a: Port, b: Port, boxes: Rect[]): Point[] {
  const da = a.dir ? axis(a.dir) : axis(sub(b.point, a.point))
  const db = b.dir ? axis(b.dir) : axis(sub(a.point, b.point))
  const s = add(a.point, mul(da, ELBOW_GAP))
  const e = add(b.point, mul(db, ELBOW_GAP))

  const xs = [(s.x + e.x) / 2, s.x, e.x]
  const ys = [(s.y + e.y) / 2, s.y, e.y]
  for (const r of boxes) {
    xs.push(r.x - ELBOW_GAP, r.x + r.w + ELBOW_GAP)
    ys.push(r.y - ELBOW_GAP, r.y + r.h + ELBOW_GAP)
  }
  const candidates = [
    ...xs.map((x) => [a.point, s, { x, y: s.y }, { x, y: e.y }, e, b.point]),
    ...ys.map((y) => [a.point, s, { x: s.x, y }, { x: e.x, y }, e, b.point]),
  ].map(simplify)

  let best: Point[] | null = null
  let bestScore = Infinity
  let fallback: Point[] = candidates[0]
  let fallbackScore = Infinity
  for (const path of candidates) {
    const score = length(path) + (path.length - 2) * BEND_COST
    if (score < fallbackScore) [fallback, fallbackScore] = [path, score]
    if (score < bestScore && !crosses(path, boxes)) [best, bestScore] = [path, score]
  }
  return best ?? fallback
}

/**
 * Right angles through the waypoints: leave `a` along its side, then from each point go on the way the line already
 * runs (turning first when that would go back) and turn once to reach the next. Dragging the middle stretch of a Z
 * sideways moves just that stretch.
 */
function elbowThrough(a: Port, b: Port, via: Point[]): Point[] {
  const da = a.dir ? axis(a.dir) : axis(sub(via[0], a.point))
  const db = b.dir ? axis(b.dir) : axis(sub(via[via.length - 1], b.point))
  const path = [a.point, add(a.point, mul(da, ELBOW_GAP))]
  let d = da
  for (const q of [...via, add(b.point, mul(db, ELBOW_GAP))]) {
    const p = path[path.length - 1]
    const ahead = d.x !== 0 ? (q.x - p.x) * d.x : (q.y - p.y) * d.y
    const corner = (d.x !== 0) === ahead >= 0 ? { x: q.x, y: p.y } : { x: p.x, y: q.y }
    path.push(corner, q)
    if (dist(corner, q) > 0) d = axis(sub(q, corner))
    else if (dist(p, corner) > 0) d = axis(sub(corner, p))
  }
  path.push(b.point)
  return simplify(path)
}

/** A smooth curve through the waypoints (Catmull-Rom), leaving and reaching items along their sides. */
function smoothThrough(a: Port, b: Port, via: Point[]): Point[] {
  const points = [a.point, ...via, b.point]
  const last = points.length - 1
  const before = a.dir ? sub(a.point, mul(a.dir, dist(a.point, points[1]))) : points[0]
  const after = b.dir ? sub(b.point, mul(b.dir, dist(b.point, points[last - 1]))) : points[last]
  const at = (i: number) => (i < 0 ? before : i > last ? after : points[i])
  const line = [points[0]]
  for (let i = 0; i < last; i++) {
    const p = points[i]
    const q = points[i + 1]
    const c1 = add(p, mul(sub(q, at(i - 1)), 1 / 6))
    const c2 = sub(q, mul(sub(at(i + 2), p), 1 / 6))
    for (let k = 1; k <= BENT_SAMPLES; k++) line.push(bezier([p, c1, c2, q], k / BENT_SAMPLES))
  }
  return line
}

/** A handle to bend a connector by: on a waypoint, or in the middle of a stretch (`axis`: an elbow's stretch moves only along it). */
export interface BendHandle {
  at: Point
  waypoint: number | null
  axis: 'x' | 'y' | null
}

/**
 * The bend handles of a connector (W2): each waypoint, and the middle of each stretch between them (of an elbow, of
 * each inner run, which drags sideways).
 */
export function bendHandles(line: Point[], routing: Routing, via: Point[]): BendHandle[] {
  const handles: BendHandle[] = via.map((at, i) => ({ at, waypoint: i, axis: null }))
  if (line.length < 2) return handles
  if (routing === 'elbow') {
    // The runs between the two stubs; a line too short to have stubs, all of it.
    const inner = line.length > 3 ? 2 : 1
    for (let i = inner; i <= line.length - inner; i++) {
      const p = line[i - 1]
      const q = line[i]
      if (dist(p, q) < 1) continue
      handles.push({ at: mul(add(p, q), 0.5), waypoint: null, axis: p.y === q.y ? 'y' : 'x' })
    }
    return handles
  }
  const stops = [line[0], ...via, line[line.length - 1]]
  for (let i = 1; i < stops.length; i++) {
    // On a curve, the point of the line halfway between the two stops.
    const at = routing === 'curved' ? onLine(line, (along(line, stops[i - 1]) + along(line, stops[i])) / 2) : mul(add(stops[i - 1], stops[i]), 0.5)
    handles.push({ at, waypoint: null, axis: null })
  }
  return handles
}

/** Where a new waypoint goes among the others: in the order they come along the line. */
export const waypointIndex = (line: Point[], via: Point[], p: Point): number => {
  const position = along(line, p)
  return via.filter((w) => along(line, w) < position).length
}

/** How far along a line its nearest point to `p` is. */
function along(line: Point[], p: Point): number {
  let best = Infinity
  let at = 0
  let walked = 0
  for (let i = 1; i < line.length; i++) {
    const a = line[i - 1]
    const ab = sub(line[i], a)
    const len2 = ab.x * ab.x + ab.y * ab.y
    const t = len2 ? Math.max(0, Math.min(1, ((p.x - a.x) * ab.x + (p.y - a.y) * ab.y) / len2)) : 0
    const d = dist(p, add(a, mul(ab, t)))
    if (d < best) [best, at] = [d, walked + Math.sqrt(len2) * t]
    walked += Math.sqrt(len2)
  }
  return at
}

/** The point at a distance along a line. */
function onLine(line: Point[], distance: number): Point {
  let left = distance
  for (let i = 1; i < line.length; i++) {
    const step = dist(line[i - 1], line[i])
    if (step >= left && step > 0) return add(line[i - 1], mul(sub(line[i], line[i - 1]), left / step))
    left -= step
  }
  return line[line.length - 1]
}

/** Drops repeated points and the middle of three in a row on one line. */
export function simplify(points: Point[]): Point[] {
  const out: Point[] = []
  for (const p of points) {
    const last = out[out.length - 1]
    if (last && Math.abs(last.x - p.x) < 0.01 && Math.abs(last.y - p.y) < 0.01) continue
    const before = out[out.length - 2]
    if (before && last && ((before.x === last.x && last.x === p.x) || (before.y === last.y && last.y === p.y))) out.pop()
    out.push(p)
  }
  return out
}

/** Whether an axis-aligned path runs through the inside of a box (touching its edge is fine). */
function crosses(path: Point[], boxes: Rect[]): boolean {
  for (let i = 1; i < path.length; i++) {
    const p = path[i - 1]
    const q = path[i]
    for (const r of boxes) {
      const x1 = Math.min(p.x, q.x)
      const x2 = Math.max(p.x, q.x)
      const y1 = Math.min(p.y, q.y)
      const y2 = Math.max(p.y, q.y)
      if (x2 > r.x + 1 && x1 < r.x + r.w - 1 && y2 > r.y + 1 && y1 < r.y + r.h - 1) return true
    }
  }
  return false
}

export function length(points: Point[]): number {
  let total = 0
  for (let i = 1; i < points.length; i++) total += dist(points[i - 1], points[i])
  return total
}

/** The point halfway along a line, by length. */
export const midpoint = (points: Point[]): Point => onLine(points, length(points) / 2)

/** Where a line crosses other lines, away from their ends (W2 line jumps). */
export function crossings(line: Point[], others: Point[][]): Point[] {
  const found: Point[] = []
  for (let i = 1; i < line.length; i++) {
    const p = line[i - 1]
    const r = sub(line[i], p)
    for (const other of others) {
      for (let j = 1; j < other.length; j++) {
        const q = other[j - 1]
        const s = sub(other[j], q)
        const denominator = r.x * s.y - r.y * s.x
        if (Math.abs(denominator) < 1e-9) continue
        const qp = sub(q, p)
        const t = (qp.x * s.y - qp.y * s.x) / denominator
        const u = (qp.x * r.y - qp.y * r.x) / denominator
        if (t > 1e-6 && t < 1 - 1e-6 && u > 1e-6 && u < 1 - 1e-6) found.push(add(p, mul(r, t)))
      }
    }
  }
  return found
}

/** The distance from a point to a line of segments. */
export function distanceTo(p: Point, points: Point[]): number {
  let best = Infinity
  for (let i = 1; i < points.length; i++) {
    const a = points[i - 1]
    const ab = sub(points[i], a)
    const len2 = ab.x * ab.x + ab.y * ab.y
    const t = len2 ? Math.max(0, Math.min(1, ((p.x - a.x) * ab.x + (p.y - a.y) * ab.y) / len2)) : 0
    best = Math.min(best, dist(p, add(a, mul(ab, t))))
  }
  return best
}

/** The boxes of the attached items, which an elbow goes around. */
export const endBoxes = (items: (BoardItem | undefined)[]): Rect[] =>
  items.filter((item): item is BoardItem => !!item).map((item) => bounds(item))
