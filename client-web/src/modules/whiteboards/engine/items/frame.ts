import type { Rect } from '../geometry'
import type { BoardItem } from '../model'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { fillWith } from './drawText'

/** The title's size and its gap above the frame, in screen pixels: it reads the same at every zoom. */
export const TITLE_SIZE = 13
const TITLE_GAP = 6

/** Where a frame's title sits, in board units: a band above its top edge, as wide as the frame. */
export function titleRect(item: BoardItem, zoom: number): Rect {
  const h = (TITLE_SIZE + TITLE_GAP * 2) / zoom
  return { x: item.x, y: item.y - h, w: item.w, h }
}

export const frameTitle = (item: BoardItem): string => (typeof item.data.title === 'string' ? item.data.title : '')

/**
 * A titled area drawn under everything else, holding the items that name it as their parent. It is grabbed by its
 * title or its border; inside, the board behaves as if it were not there.
 */
export const frameType: ItemTypeDefinition = {
  type: 'frame',
  styles: ['fill', 'noFill'],
  defaultSize: { w: 800, h: 600 },
  create: () => ({ title: '', style: { fill: 'white' } }),
  draw(item, env) {
    const { ctx } = env
    const fill = item.data.style?.fill ?? 'white'
    if (fill !== 'none') fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    ctx.strokeStyle = env.host.color('muted')
    ctx.lineWidth = 1 / env.zoom
    ctx.strokeRect(0, 0, item.w, item.h)

    const title = frameTitle(item)
    if (!title) return
    const size = TITLE_SIZE / env.zoom
    ctx.save()
    ctx.beginPath()
    ctx.rect(0, -size * 2, item.w, size * 2)
    ctx.clip()
    ctx.font = `500 ${size}px ${env.host.fontFamily}`
    ctx.fillStyle = env.host.color('muted')
    ctx.textBaseline = 'bottom'
    ctx.fillText(title, 0, -TITLE_GAP / env.zoom)
    ctx.restore()
  },
  hitTest(item, p, tolerance) {
    const inside = p.x > tolerance && p.y > tolerance && p.x < item.w - tolerance && p.y < item.h - tolerance
    const near = p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance
    return near && !inside
  },
  textBox: () => null,
  container: 'frame',
  fixedRotation: true,
}

export const registerFrame = (): void => registerItemType(frameType)
