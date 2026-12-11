import type { Point, Rect } from '../../geometry'
import type { BoardItem } from '../../model'
import { registerItemType, type DrawEnv, type ItemTypeDefinition, type PlaceContext } from '../../registry'
import { LINE_HEIGHT, fontSizeOf } from '../../textLayout'
import { drawText, textLayout } from '../drawText'
import { columnPort, referenceOf, referenceShape } from '../dbtable'
import { crossings, distanceTo, endBoxes, flatWaypoints, isAttached, midpoint, port, reference, route, waypointsOf, type ConnectorEnd, type Route, type Routing } from './routing'

/** Line widths by size, in board units. */
export const WIDTHS: Record<string, number> = { s: 1.5, m: 2.5, l: 4 }
const LABEL_WIDTH = 240
const LABEL_HEIGHT = 80
const LABEL_PAD = 4

/** What the store computed for a placed connector; kept on the item under a symbol, so it is never saved. */
interface Placement {
  route: Route
  /** The label's box, centered on the line's middle, in board units. */
  label: Rect
  /** A reference's heads and line, worked out from its columns: they take the place of the style's. */
  derived?: { startArrow: string; endArrow: string; dash: string }
}

const PLACEMENT = Symbol('placement')

type Placed = BoardItem & { [PLACEMENT]?: Placement }

export const placementOf = (item: BoardItem): Placement | undefined => (item as Placed)[PLACEMENT]

const styleOf = (item: BoardItem) =>
  (item.data.style ?? {}) as { stroke?: string; strokeWidth?: string; dash?: string; startArrow?: string; endArrow?: string }

const hasLabel = (item: BoardItem): boolean => Array.isArray(item.data.label) && item.data.label.length > 0

const widthOf = (item: BoardItem): number => WIDTHS[styleOf(item).strokeWidth ?? 'm'] ?? WIDTHS.m

const arrowSize = (width: number): number => 6 + width * 2.5

/** How far the line stops short of the end, so a head covers its tip (an open one is drawn on the background). */
export function inset(kind: string | undefined, size: number): number {
  if (kind === 'triangle') return size * 0.9
  if (kind === 'triangle-open') return size
  if (kind === 'diamond' || kind === 'diamond-open') return size * 1.2
  if (kind === 'circle' || kind === 'circle-open') return size * 0.8
  return 0
}

function place(item: BoardItem, board: PlaceContext): BoardItem {
  const find = (id: string) => board.get(id)
  const from = item.data.from as ConnectorEnd
  const to = item.data.to as ConnectorEnd
  const routing = (item.data.routing as Routing | undefined) ?? 'straight'
  const origin = { x: 0, y: 0 }
  const refFrom = reference(from, find) ?? reference(to, find) ?? origin
  const refTo = reference(to, find) ?? refFrom
  // Each auto end aims at the other's exact spot, found from a first guess at its own; or at its nearest bend.
  const via = waypointsOf(item)
  const first = via[0]
  const last = via[via.length - 1]
  const guess = port(from, first ?? refTo, routing, find) ?? { point: refFrom, dir: null }
  let b = port(to, last ?? guess.point, routing, find) ?? { point: refTo, dir: null }
  let a = port(from, first ?? b.point, routing, find) ?? guess
  // A reference between tables leaves the first FK column's row and arrives at the column it refers to.
  const pair = referenceOf(item)?.columns[0]
  const child = isAttached(from) ? find(from.item) : undefined
  const parent = isAttached(to) ? find(to.item) : undefined
  let derived: Placement['derived']
  if (pair && child?.type === 'dbtable' && parent?.type === 'dbtable') {
    a = columnPort(child, pair.from, first ?? { x: parent.x + parent.w / 2, y: 0 })
    b = columnPort(parent, pair.to, last ?? { x: child.x + child.w / 2, y: 0 })
    const shape = referenceShape(referenceOf(item)!, child)
    derived = { startArrow: shape.childEnd, endArrow: shape.parentEnd, dash: shape.identifying ? 'solid' : 'dashed' }
  }
  const attached = [from, to].map((end) => (isAttached(end) ? find(end.item) : undefined))
  const path = route(a, b, routing, endBoxes(attached), via)

  const mid = midpoint(path.line)
  const label = { x: mid.x - LABEL_WIDTH / 2, y: mid.y - LABEL_HEIGHT / 2, w: LABEL_WIDTH, h: LABEL_HEIGHT }
  const pad = arrowSize(widthOf(item)) + widthOf(item)
  const xs = path.line.map((p) => p.x)
  const ys = path.line.map((p) => p.y)
  if (hasLabel(item)) {
    xs.push(label.x, label.x + label.w)
    ys.push(label.y, label.y + label.h)
  }
  const x = Math.min(...xs) - pad
  const y = Math.min(...ys) - pad
  const placed: Placed = {
    ...item,
    x,
    y,
    w: Math.max(...xs) + pad - x,
    h: Math.max(...ys) + pad - y,
    rotation: 0,
  }
  placed[PLACEMENT] = { route: path, label, derived }
  return placed
}

function drawHead(ctx: CanvasRenderingContext2D, kind: string | undefined, tip: Point, dir: Point, size: number, background: string) {
  if (!kind || kind === 'none') return
  // `dir` points out of the line: the head's back is behind the tip, against it.
  const back = (k: number): Point => ({ x: tip.x - dir.x * size * k, y: tip.y - dir.y * size * k })
  const side = (p: Point, k: number): Point => ({ x: p.x - dir.y * size * k, y: p.y + dir.x * size * k })
  if (kind.startsWith('er-')) {
    crowsFoot(ctx, kind, back, side, size, background)
    return
  }
  const open = kind.endsWith('-open')
  if (open) kind = kind.slice(0, -'-open'.length)
  ctx.beginPath()
  if (open) {
    // Drawn on the background, its outline in the line's color.
    if (kind === 'circle') {
      const c = back(0.4)
      ctx.moveTo(c.x + size * 0.4, c.y)
      ctx.arc(c.x, c.y, size * 0.4, 0, Math.PI * 2)
    } else headPath(ctx, kind, tip, back, side)
    ctx.closePath()
    const fill = ctx.fillStyle
    ctx.fillStyle = background
    ctx.fill()
    ctx.fillStyle = fill
    ctx.stroke()
    return
  }
  if (kind === 'circle') {
    const c = back(0.4)
    ctx.arc(c.x, c.y, size * 0.4, 0, Math.PI * 2)
    ctx.fill()
    return
  }
  if (kind === 'arrow') {
    const base = back(1)
    const left = side(base, 0.5)
    const right = side(base, -0.5)
    ctx.moveTo(left.x, left.y)
    ctx.lineTo(tip.x, tip.y)
    ctx.lineTo(right.x, right.y)
    ctx.stroke()
    return
  }
  headPath(ctx, kind, tip, back, side)
  ctx.closePath()
  ctx.fill()
}

/** A diamond's or a triangle's outline from the tip. */
function headPath(ctx: CanvasRenderingContext2D, kind: string, tip: Point, back: (k: number) => Point, side: (p: Point, k: number) => Point) {
  if (kind === 'diamond') {
    const mid = back(0.6)
    const end = back(1.2)
    const left = side(mid, 0.4)
    const right = side(mid, -0.4)
    ctx.moveTo(tip.x, tip.y)
    ctx.lineTo(left.x, left.y)
    ctx.lineTo(end.x, end.y)
    ctx.lineTo(right.x, right.y)
  } else {
    const base = back(1)
    const left = side(base, 0.5)
    const right = side(base, -0.5)
    ctx.moveTo(tip.x, tip.y)
    ctx.lineTo(left.x, left.y)
    ctx.lineTo(right.x, right.y)
  }
}

/**
 * A crow's foot end: from the entity outward, the most (a bar for one, the foot for many) then the least
 * (a bar for one, a circle for zero).
 */
function crowsFoot(
  ctx: CanvasRenderingContext2D,
  kind: string,
  back: (k: number) => Point,
  side: (p: Point, k: number) => Point,
  size: number,
  background: string,
) {
  const many = kind === 'er-many' || kind.endsWith('-many')
  const bar = (k: number) => {
    const p = back(k)
    const a = side(p, 0.5)
    const b = side(p, -0.5)
    ctx.beginPath()
    ctx.moveTo(a.x, a.y)
    ctx.lineTo(b.x, b.y)
    ctx.stroke()
  }
  if (many) {
    const root = back(1)
    const tip = back(0)
    ctx.beginPath()
    for (const k of [0.55, 0, -0.55]) {
      const end = side(tip, k)
      ctx.moveTo(root.x, root.y)
      ctx.lineTo(end.x, end.y)
    }
    ctx.stroke()
  } else bar(0.45)
  const least = kind === 'er-many' ? null : kind === 'er-one' || kind === 'er-one-many' ? 'one' : 'zero'
  const at = many ? 1.35 : 0.9
  if (least === 'one') bar(at)
  else if (least === 'zero') {
    const c = back(at + 0.3)
    ctx.beginPath()
    ctx.moveTo(c.x + size * 0.3, c.y)
    ctx.arc(c.x, c.y, size * 0.3, 0, Math.PI * 2)
    const fill = ctx.fillStyle
    ctx.fillStyle = background
    ctx.fill()
    ctx.fillStyle = fill
    ctx.stroke()
  }
}

/** A copy of the line with its first point moved toward the second by `by` (to leave room for a head). */
function pull(points: Point[], dir: Point, by: number): Point[] {
  // Always a copy: the caller reverses it, and the stored route must stay as it is.
  if (!by || points.length < 2) return [...points]
  const [first, ...rest] = points
  return [{ x: first.x - dir.x * by, y: first.y - dir.y * by }, ...rest]
}

function draw(item: BoardItem, env: DrawEnv) {
  const placement = placementOf(item)
  if (!placement) return
  const { ctx, host } = env
  const { route: path } = placement
  const style = { ...styleOf(item), ...placement.derived }
  const width = widthOf(item)
  const size = arrowSize(width)
  const color = host.color(style.stroke ?? 'gray')

  ctx.save()
  ctx.translate(-item.x, -item.y)
  ctx.strokeStyle = color
  ctx.fillStyle = color
  // Far out, a hairline at least a pixel wide on screen.
  ctx.lineWidth = Math.max(width, 1 / env.zoom)
  ctx.lineJoin = 'round'
  ctx.lineCap = style.dash === 'dotted' ? 'round' : 'butt'
  if (style.dash === 'dashed') ctx.setLineDash([width * 4, width * 3])
  else if (style.dash === 'dotted') ctx.setLineDash([0.1, width * 2.5])

  const startCut = inset(style.startArrow, size)
  const endCut = inset(style.endArrow, size)
  ctx.beginPath()
  if (path.curve) {
    const [p0, c1, c2, p3] = path.curve
    const [s] = pull([p0, c1], path.startDir, startCut)
    const [e] = pull([p3, c2], path.endDir, endCut)
    ctx.moveTo(s.x, s.y)
    ctx.bezierCurveTo(c1.x, c1.y, c2.x, c2.y, e.x, e.y)
  } else {
    const line = pull(pull(path.line, path.startDir, startCut).reverse(), path.endDir, endCut).reverse()
    // Line jumps: a small arc over each connector below that this one crosses; curves cross without one.
    const jumps = env.under && !env.lod ? jumpsOver(item, env.under(item)) : []
    const radius = JUMP_RADIUS + width
    line.forEach((p, i) => {
      if (!i) return ctx.moveTo(p.x, p.y)
      if (jumps.length) jumpAlong(ctx, line[i - 1], p, jumps, radius)
      ctx.lineTo(p.x, p.y)
    })
  }
  ctx.stroke()
  ctx.setLineDash([])
  if (!env.lod) {
    ctx.lineCap = 'round'
    const background = host.color('canvas')
    drawHead(ctx, style.startArrow, path.line[0], path.startDir, size, background)
    drawHead(ctx, style.endArrow, path.line[path.line.length - 1], path.endDir, size, background)
  }
  ctx.restore()

  if (hasLabel(item)) drawLabel(item, env)
}

/** How big a line jump is, past the line's width, in board units. */
const JUMP_RADIUS = 4

/** Where a connector crosses the straight and elbow connectors given. */
function jumpsOver(item: BoardItem, below: BoardItem[]): Point[] {
  const line = placementOf(item)?.route.line
  if (!line) return []
  const others = below
    .filter((other) => other.id !== item.id && !placementOf(other)?.route.curve)
    .map((other) => placementOf(other)?.route.line)
    .filter((other): other is Point[] => !!other)
  return others.length ? crossings(line, others) : []
}

/** Draws the arcs of the jumps lying on the segment from `a` to `b`, in order, leaving the line at the last one. */
function jumpAlong(ctx: CanvasRenderingContext2D, a: Point, b: Point, jumps: Point[], radius: number) {
  const length = Math.hypot(b.x - a.x, b.y - a.y)
  if (length < radius * 4) return
  const ux = (b.x - a.x) / length
  const uy = (b.y - a.y) / length
  const angle = Math.atan2(uy, ux)
  const on = jumps
    .map((c) => ({ c, t: (c.x - a.x) * ux + (c.y - a.y) * uy, off: Math.abs((c.x - a.x) * uy - (c.y - a.y) * ux) }))
    .filter((j) => j.off < 0.5 && j.t > radius * 2 && j.t < length - radius * 2)
    .sort((j, k) => j.t - k.t)
  let last = -Infinity
  for (const { c, t } of on) {
    if (t - last < radius * 2) continue
    last = t
    ctx.lineTo(c.x - ux * radius, c.y - uy * radius)
    ctx.arc(c.x, c.y, radius, angle + Math.PI, angle)
  }
}

/** The label on a patch of the board's background, so the line does not run through it. */
function drawLabel(item: BoardItem, env: DrawEnv) {
  const box = connectorType.textBox(item)!
  const text = asText(item)
  const { lines } = textLayout(text, box, env.layout, env.measure, env.host.fontFamily)
  if (!lines.length) return
  const lineHeight = fontSizeOf(text.data.style) * LINE_HEIGHT
  let left = Infinity
  let right = -Infinity
  for (const line of lines) {
    const first = line.marker?.x ?? line.segments[0]?.x ?? 0
    const last = line.segments[line.segments.length - 1]
    left = Math.min(left, first)
    right = Math.max(right, last ? last.x + last.width : first)
  }
  const height = lines.length * lineHeight
  env.ctx.fillStyle = env.host.color('canvas')
  env.ctx.fillRect(box.x + left - LABEL_PAD, box.y + (box.h - height) / 2 - LABEL_PAD / 2, right - left + LABEL_PAD * 2, height + LABEL_PAD)
  drawText(text, box, 'canvas', env)
}

/** The label as text: small and centered (a connector's style has no text fields). */
const asText = (item: BoardItem): BoardItem => ({ ...item, data: { ...item.data, text: hasLabel(item) ? item.data.label as BoardItem['data']['text'] : [], style: { fontSize: 's', align: 'center', valign: 'middle' } } })

export const connectorType: ItemTypeDefinition = {
  type: 'connector',
  styles: ['stroke', 'strokeWidth', 'dash', 'routing', 'startArrow', 'endArrow'],
  // A reference between database tables also opens the table panel.
  // A reference's heads and dash come from its columns; the table panel shows them instead.
  stylesFor: (item) => (item.data.reference ? ['stroke', 'strokeWidth', 'routing', 'details'] : ['stroke', 'strokeWidth', 'dash', 'routing', 'startArrow', 'endArrow']),
  defaultSize: { w: 1, h: 1 },
  create: () => ({ routing: 'straight', style: { stroke: 'gray', strokeWidth: 'm', dash: 'solid', startArrow: 'none', endArrow: 'triangle' } }),
  draw,
  hitTest(item, local, tolerance) {
    const placement = placementOf(item)
    if (!placement) return false
    const p = { x: local.x + item.x, y: local.y + item.y }
    if (distanceTo(p, placement.route.line) <= tolerance + widthOf(item) / 2 + 2) return true
    if (!hasLabel(item)) return false
    const box = connectorType.textBox(item)!
    return local.x >= box.x && local.x <= box.x + box.w && local.y >= box.y && local.y <= box.y + box.h
  },
  textBox(item) {
    const label = placementOf(item)?.label
    return label ? { x: label.x - item.x, y: label.y - item.y, w: label.w, h: label.h } : null
  },
  line: (item) => placementOf(item)?.route.line ?? [],
  textKey: 'label',
  asText,
  place,
  attachedTo: (item) =>
    [item.data.from, item.data.to].filter((end): end is { item: string } => !!end && isAttached(end as ConnectorEnd)).map((end) => end.item),
  relink(item, id) {
    const line = placementOf(item)?.route.line ?? []
    const moved: Record<string, unknown> = {}
    for (const [key, at] of [['from', line[0]], ['to', line[line.length - 1]]] as const) {
      const old = item.data[key] as ConnectorEnd
      if (!old || !isAttached(old)) continue
      const now = id(old.item)
      // An end on an item left behind stays where it was, free.
      moved[key] = now ? { ...old, item: now } : { x: at?.x ?? 0, y: at?.y ?? 0 }
    }
    return { data: { ...item.data, ...moved } }
  },
  translate(item, dx, dy) {
    const moved: Record<string, unknown> = {}
    for (const key of ['from', 'to'] as const) {
      const end = item.data[key] as ConnectorEnd
      if (end && !isAttached(end)) moved[key] = { x: end.x + dx, y: end.y + dy }
    }
    // Its bends move with it.
    const via = waypointsOf(item)
    if (via.length) moved.waypoints = flatWaypoints(via.map((p) => ({ x: p.x + dx, y: p.y + dy })))
    return { data: { ...item.data, ...moved } }
  },
}

export const registerConnector = (): void => registerItemType(connectorType)
