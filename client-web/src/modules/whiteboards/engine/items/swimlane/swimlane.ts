import type { Point, Rect } from '../../geometry'
import type { BoardItem } from '../../model'
import { registerItemType, type ItemTypeDefinition } from '../../registry'
import { inkOn, fillWith } from '../drawText'

/** The pool's title strip and each lane's, across the lanes, in board units. */
export const POOL_HEADER = 40
export const LANE_HEADER = 40
/** A lane is never squeezed under this many units by dragging the line between two lanes. */
export const MIN_LANE = 40

export interface Lane {
  title: string
  size: number
}

export const lanesOf = (item: BoardItem): Lane[] => {
  const lanes = Array.isArray(item.lanes) ? (item.lanes as Lane[]).filter((l) => l && typeof l.size === 'number' && l.size > 0) : []
  return lanes.length ? lanes : [{ title: '', size: 1 }]
}

export const isVertical = (item: BoardItem): boolean => item.direction === 'vertical'

/** How long the pool is across its lanes: its height when they are rows, its width when they are columns. */
const span = (item: BoardItem) => (isVertical(item) ? item.w : item.h)

/** Where each lane starts and ends across the pool, in the item's frame (sizes are relative to each other). */
export function laneEdges(item: BoardItem): number[] {
  const lanes = lanesOf(item)
  const total = lanes.reduce((sum, l) => sum + l.size, 0)
  const edges = [0]
  for (const l of lanes) edges.push(edges[edges.length - 1] + (l.size / total) * span(item))
  return edges
}

/** The pool's title strip, in the item's frame. */
export const poolHeader = (item: BoardItem): Rect =>
  isVertical(item) ? { x: 0, y: 0, w: item.w, h: POOL_HEADER } : { x: 0, y: 0, w: POOL_HEADER, h: item.h }

/** A lane's title strip, in the item's frame. */
export function laneHeader(item: BoardItem, i: number): Rect {
  const edges = laneEdges(item)
  return isVertical(item)
    ? { x: edges[i], y: POOL_HEADER, w: edges[i + 1] - edges[i], h: LANE_HEADER }
    : { x: POOL_HEADER, y: edges[i], w: LANE_HEADER, h: edges[i + 1] - edges[i] }
}

const inside = (r: Rect, p: Point) => p.x >= r.x && p.y >= r.y && p.x <= r.x + r.w && p.y <= r.y + r.h

/** What title is under a point of the item's frame: the pool's (-1), a lane's (its index), or none (null). */
export function titleAt(item: BoardItem, p: Point): number | null {
  if (inside(poolHeader(item), p)) return -1
  const i = lanesOf(item).findIndex((_, k) => inside(laneHeader(item, k), p))
  return i < 0 ? null : i
}

/** The line between lane `i` and lane `i + 1` near a point of the item's frame, or null. */
export function dividerAt(item: BoardItem, p: Point, tolerance: number): number | null {
  const edges = laneEdges(item)
  const across = isVertical(item) ? p.x : p.y
  const along = isVertical(item) ? p.y : p.x
  if (along < POOL_HEADER || along > (isVertical(item) ? item.h : item.w)) return null
  for (let i = 1; i < edges.length - 1; i++) if (Math.abs(across - edges[i]) <= tolerance) return i - 1
  return null
}

/** The lanes with the line between lane `i` and lane `i + 1` moved to `at` across the pool; sizes become board units. */
export function movedDivider(item: BoardItem, i: number, at: number): Lane[] {
  const edges = laneEdges(item)
  const clamped = Math.min(Math.max(at, edges[i] + MIN_LANE), edges[i + 2] - MIN_LANE)
  return lanesOf(item).map((l, k) => ({
    ...l,
    size: Math.round(k === i ? clamped - edges[i] : k === i + 1 ? edges[i + 2] - clamped : edges[k + 1] - edges[k]),
  }))
}

/** A title written along a strip: across it when the strip stands (rows' titles), level when it lies. */
function title(ctx: CanvasRenderingContext2D, text: string, r: Rect, standing: boolean, font: string, color: string) {
  if (!text) return
  ctx.save()
  ctx.beginPath()
  ctx.rect(r.x, r.y, r.w, r.h)
  ctx.clip()
  ctx.translate(r.x + r.w / 2, r.y + r.h / 2)
  if (standing) ctx.rotate(-Math.PI / 2)
  ctx.font = font
  ctx.fillStyle = color
  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'
  ctx.fillText(text, 0, 0)
  ctx.restore()
}

/**
 * A swimlane (spec Q7 D2): a titled pool split into lanes, rows or columns. Like a frame it holds the items that name
 * it as their parent and is grabbed by its titles and border; unlike one it sits inside a frame and is not a slide.
 */
export const swimlaneType: ItemTypeDefinition = {
  type: 'swimlane',
  defaultSize: { w: 1200, h: 600 },
  create: () => ({
    title: 'Pool',
    direction: 'horizontal',
    lanes: [
      { title: 'Lane 1', size: 1 },
      { title: 'Lane 2', size: 1 },
    ],
    style: { fill: 'white' },
  }),
  draw(item, env) {
    const { ctx, host } = env
    const fill = (item.style as { fill?: string } | undefined)?.fill ?? 'white'
    const vertical = isVertical(item)
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = Math.max(1.5, 1 / env.zoom)
    ctx.strokeRect(0, 0, item.w, item.h)

    const edges = laneEdges(item)
    const lanes = lanesOf(item)
    const head = poolHeader(item)
    ctx.beginPath()
    if (vertical) {
      ctx.moveTo(0, POOL_HEADER)
      ctx.lineTo(item.w, POOL_HEADER)
      ctx.moveTo(0, POOL_HEADER + LANE_HEADER)
      ctx.lineTo(item.w, POOL_HEADER + LANE_HEADER)
      for (let i = 1; i < edges.length - 1; i++) {
        ctx.moveTo(edges[i], POOL_HEADER)
        ctx.lineTo(edges[i], item.h)
      }
    } else {
      ctx.moveTo(POOL_HEADER, 0)
      ctx.lineTo(POOL_HEADER, item.h)
      ctx.moveTo(POOL_HEADER + LANE_HEADER, 0)
      ctx.lineTo(POOL_HEADER + LANE_HEADER, item.h)
      for (let i = 1; i < edges.length - 1; i++) {
        ctx.moveTo(POOL_HEADER, edges[i])
        ctx.lineTo(item.w, edges[i])
      }
    }
    ctx.stroke()

    if (env.lod) return
    const ink = inkOn(host.color, fill)
    title(ctx, typeof item.title === 'string' ? item.title : '', head, !vertical, `600 16px ${host.fontFamily}`, ink)
    lanes.forEach((l, i) => title(ctx, l.title, laneHeader(item, i), !vertical, `500 14px ${host.fontFamily}`, ink))
  },
  hitTest(item, p, tolerance) {
    const near = p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance
    if (!near) return false
    if (titleAt(item, p) !== null) return true
    // Inside the lanes the board behaves as if the pool were not there; its border grabs it.
    return !(p.x > tolerance && p.y > tolerance && p.x < item.w - tolerance && p.y < item.h - tolerance)
  },
  textBox: () => null,
  styles: ['fill', 'fillOpacity'],
  connectable: true,
  container: 'pool',
  divider: {
    at: dividerAt,
    cursor: (item) => (isVertical(item) ? 'col-resize' : 'row-resize'),
    move: (item, index, p) => ({ lanes: movedDivider(item, index, isVertical(item) ? p.x : p.y) }),
  },
  layer: 1,
  fixedRotation: true,
}

export const registerSwimlane = (): void => registerItemType(swimlaneType)
