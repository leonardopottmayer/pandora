import type { Point, Rect } from '../geometry'
import type { BoardItem } from '../model'
import { registerItemType, type ItemTypeDefinition, type TextSlot } from '../registry'
import { fillWith, inkOn } from './drawText'

/** The pool's title strip and each lane's, across the lanes, in board units. */
export const POOL_HEADER = 40
export const LANE_HEADER = 40
/** A lane is never squeezed under this many units by dragging the line between two lanes. */
export const MIN_LANE = 40
export const MAX_LANES = 20
const POOL_KEY = 'pool'

export interface Lane {
  title: string
  size: number
}

export const lanesOf = (item: BoardItem): Lane[] => {
  const lanes = Array.isArray(item.data.lanes) ? (item.data.lanes as Lane[]).filter((l) => l && typeof l.size === 'number' && l.size > 0) : []
  return lanes.length ? lanes.map((l) => ({ title: typeof l.title === 'string' ? l.title : '', size: l.size })) : [{ title: '', size: 1 }]
}

const isVertical = (item: BoardItem): boolean => item.data.direction === 'vertical'

/** How long the pool is across its lanes: its height when they are rows, its width when they are columns. */
const span = (item: BoardItem) => (isVertical(item) ? item.w : item.h)

/** Where each lane starts and ends across the pool, in the item's frame (sizes are relative to each other). */
function laneEdges(item: BoardItem): number[] {
  const lanes = lanesOf(item)
  const total = lanes.reduce((sum, l) => sum + l.size, 0)
  const edges = [0]
  for (const l of lanes) edges.push(edges[edges.length - 1] + (l.size / total) * span(item))
  return edges
}

/** The pool's title strip, in the item's frame. */
const poolHeader = (item: BoardItem): Rect => (isVertical(item) ? { x: 0, y: 0, w: item.w, h: POOL_HEADER } : { x: 0, y: 0, w: POOL_HEADER, h: item.h })

/** A lane's title strip, in the item's frame. */
function laneHeader(item: BoardItem, i: number): Rect {
  const edges = laneEdges(item)
  return isVertical(item)
    ? { x: edges[i], y: POOL_HEADER, w: edges[i + 1] - edges[i], h: LANE_HEADER }
    : { x: POOL_HEADER, y: edges[i], w: LANE_HEADER, h: edges[i + 1] - edges[i] }
}

const inside = (r: Rect, p: Point) => p.x >= r.x && p.y >= r.y && p.x <= r.x + r.w && p.y <= r.y + r.h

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
 * A swimlane: a titled pool split into lanes, rows or columns. Like a frame it holds the items that name it as their
 * parent and is grabbed by its titles and border; unlike one it sits inside a frame and is not a slide.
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
    const fill = String(item.data.style?.fill ?? 'white')
    const vertical = isVertical(item)
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = Math.max(1.5, 1 / env.zoom)
    ctx.strokeRect(0, 0, item.w, item.h)

    const edges = laneEdges(item)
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
    title(ctx, typeof item.data.title === 'string' ? item.data.title : '', poolHeader(item), !vertical, `600 16px ${host.fontFamily}`, ink)
    lanesOf(item).forEach((l, i) => title(ctx, l.title, laneHeader(item, i), !vertical, `500 14px ${host.fontFamily}`, ink))
  },
  hitTest(item, p, tolerance) {
    const near = p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance
    if (!near) return false
    if (inside(poolHeader(item), p) || lanesOf(item).some((_, i) => inside(laneHeader(item, i), p))) return true
    // Inside the lanes the board behaves as if the pool were not there; its border grabs it.
    return !(p.x > tolerance && p.y > tolerance && p.x < item.w - tolerance && p.y < item.h - tolerance)
  },
  textBox: () => null,
  titles: (item): TextSlot[] => [{ key: POOL_KEY, box: poolHeader(item) }, ...lanesOf(item).map((_, i) => ({ key: String(i), box: laneHeader(item, i) }))],
  titleText: (item, key) => (key === POOL_KEY ? String(item.data.title ?? '') : (lanesOf(item)[Number(key)]?.title ?? '')),
  withTitle: (item, key, text) =>
    key === POOL_KEY ? { ...item.data, title: text } : { ...item.data, lanes: lanesOf(item).map((l, i) => (i === Number(key) ? { ...l, title: text } : l)) },
  styles: ['fill', 'fillOpacity', 'direction', 'addLane', 'removeLane'],
  commands: {
    direction: (item) => ({ ...item.data, direction: isVertical(item) ? 'horizontal' : 'vertical' }),
    addLane(item) {
      const lanes = lanesOf(item)
      if (lanes.length >= MAX_LANES) return item.data
      const size = lanes.reduce((sum, l) => sum + l.size, 0) / lanes.length
      return { ...item.data, lanes: [...lanes, { title: `Lane ${lanes.length + 1}`, size }] }
    },
    removeLane: (item) => (lanesOf(item).length <= 1 ? item.data : { ...item.data, lanes: lanesOf(item).slice(0, -1) }),
  },
  divider: {
    at(item, p, tolerance) {
      const edges = laneEdges(item)
      const across = isVertical(item) ? p.x : p.y
      const along = isVertical(item) ? p.y : p.x
      if (along < POOL_HEADER || along > (isVertical(item) ? item.h : item.w)) return null
      for (let i = 1; i < edges.length - 1; i++) if (Math.abs(across - edges[i]) <= tolerance) return i - 1
      return null
    },
    cursor: (item) => (isVertical(item) ? 'col-resize' : 'row-resize'),
    move(item, i, p) {
      const edges = laneEdges(item)
      const at = Math.min(Math.max(isVertical(item) ? p.x : p.y, edges[i] + MIN_LANE), edges[i + 2] - MIN_LANE)
      const lanes = lanesOf(item).map((l, k) => ({
        ...l,
        size: Math.round(k === i ? at - edges[i] : k === i + 1 ? edges[i + 2] - at : edges[k + 1] - edges[k]),
      }))
      return { ...item.data, lanes }
    },
  },
  container: 'pool',
  fixedRotation: true,
}

export const registerSwimlane = (): void => registerItemType(swimlaneType)
