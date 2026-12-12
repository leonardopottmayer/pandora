import type { Rect } from '../geometry'
import type { BoardItem } from '../model'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { drawText, fillWith } from './drawText'

/** How long a turn takes. */
export const TURN_MS = 260
const PADDING = 16

/** When each card last turned, for the animation; not saved. */
const turnedAt = new Map<string, number>()

const isFlipped = (item: BoardItem): boolean => item.data.flipped === true
const box = (item: BoardItem): Rect => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) })

/** The card as the side shown: its back's text on its back's fill when flipped. */
const shownSide = (item: BoardItem): BoardItem =>
  isFlipped(item) ? { ...item, data: { ...item.data, text: item.data.back as BoardItem['data']['text'], style: { ...item.data.style, fill: String(item.data.style?.backFill ?? 'yellow') } } } : item

/** Turns a card, with the animation: the patch of its data. */
export function flipped(item: BoardItem): BoardItem['data'] {
  turnedAt.set(item.id, performance.now())
  const data = { ...item.data }
  if (isFlipped(item)) delete data.flipped
  else data.flipped = true
  return data
}

/** Whether a card is still turning (the engine keeps drawing meanwhile). */
export const turning = (): boolean => turnedAt.size > 0

/**
 * A flip card: a front (`text`) and a back (`back`), each with its own fill; the side shown (`flipped`) is saved.
 * Double-click edits the side shown; the selection bar turns it.
 */
export const cardType: ItemTypeDefinition = {
  type: 'card',
  defaultSize: { w: 240, h: 160 },
  create: () => ({ text: [], back: [], style: { fill: 'white', backFill: 'yellow', fontSize: 'auto' } }),
  draw(item, env) {
    const { ctx } = env
    // Half way through a turn the side changes; the card narrows to nothing and opens again.
    const started = turnedAt.get(item.id)
    const progress = started === undefined ? 1 : Math.min(1, (performance.now() - started) / TURN_MS)
    if (progress >= 1) turnedAt.delete(item.id)
    const side = progress < 0.5 ? shownSide({ ...item, data: { ...item.data, flipped: !isFlipped(item) } }) : shownSide(item)
    ctx.save()
    if (progress < 1) {
      ctx.translate(item.w / 2, 0)
      ctx.scale(Math.max(0.02, Math.abs(Math.cos(Math.PI * progress))), 1)
      ctx.translate(-item.w / 2, 0)
    }
    if (!env.lod) {
      ctx.shadowColor = 'rgba(0, 0, 0, 0.18)'
      ctx.shadowBlur = 8
      ctx.shadowOffsetY = 3
    }
    const fill = String(side.data.style?.fill ?? 'white')
    ctx.beginPath()
    ctx.roundRect(0, 0, item.w, item.h, 10)
    fillWith(side, env, fill)
    ctx.shadowColor = 'transparent'
    ctx.shadowBlur = 0
    ctx.shadowOffsetY = 0
    drawText(side, box(item), fill, env)
    ctx.restore()
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => box(item),
  textKey: (item) => (isFlipped(item) ? 'back' : 'text'),
  asText: shownSide,
  // `flip` takes no value: it shows the selection bar's turn button.
  styles: ['fill', 'backFill', 'fillOpacity', 'fontSize', 'fontAuto', 'font', 'align', 'valign', 'flip'],
}

export const registerCard = (): void => registerItemType(cardType)
