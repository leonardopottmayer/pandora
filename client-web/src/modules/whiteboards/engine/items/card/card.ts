import type { Rect } from '../../geometry'
import type { BoardItem, RichText } from '../../model'
import { registerItemType, type ItemTypeDefinition } from '../../registry'
import { drawText, fillWith } from '../drawText'

export const BACK_SLOT = 'back'
/** How long a turn takes. */
export const TURN_MS = 260
const PADDING = 16
/** The turn button, in screen pixels: its radius and its center's distance from the bottom right corner. */
const BUTTON_RADIUS = 11
const BUTTON_INSET = 18
/** The card must be this many times the button's size on screen to show it. */
const BUTTON_ROOM = 4

/** When each card last turned, for the animation; not saved. */
const turnedAt = new Map<string, number>()

const isFlipped = (item: BoardItem): boolean => item.flipped === true
const style = (item: BoardItem) => (item.style ?? {}) as { fill?: string; backFill?: string }
const box = (item: BoardItem): Rect => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) })
const showsButton = (item: BoardItem, zoom: number) => Math.min(item.w, item.h) * zoom >= BUTTON_RADIUS * 2 * BUTTON_ROOM

/**
 * A flip card (W6 D4): a front (`text`) and a back (`back`), each with its own fill; the side shown (`flipped`) is
 * saved. The button at its bottom right turns it, with a short animation.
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
    const back = progress < 0.5 ? !isFlipped(item) : isFlipped(item)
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
    const fill = back ? (style(item).backFill ?? 'yellow') : (style(item).fill ?? 'white')
    ctx.beginPath()
    ctx.roundRect(0, 0, item.w, item.h, 10)
    fillWith(item, env, fill)
    ctx.shadowColor = 'transparent'
    ctx.shadowBlur = 0
    ctx.shadowOffsetY = 0
    drawText(item, box(item), fill, env, (back ? item.back : item.text) as RichText | undefined)
    if (showsButton(item, env.zoom)) {
      const r = BUTTON_RADIUS / env.zoom
      const cx = item.w - BUTTON_INSET / env.zoom
      const cy = item.h - BUTTON_INSET / env.zoom
      ctx.beginPath()
      ctx.arc(cx, cy, r, 0, Math.PI * 2)
      ctx.fillStyle = 'rgba(0, 0, 0, 0.08)'
      ctx.fill()
      // Two arrows round the circle: "turn".
      ctx.strokeStyle = env.host.color('muted')
      ctx.lineWidth = 1.5 / env.zoom
      ctx.beginPath()
      ctx.arc(cx, cy, r * 0.5, Math.PI * 1.1, Math.PI * 1.9)
      ctx.stroke()
      ctx.beginPath()
      ctx.arc(cx, cy, r * 0.5, Math.PI * 0.1, Math.PI * 0.9)
      ctx.stroke()
    }
    ctx.restore()
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => box(item),
  // Double-click edits the side shown: the back is a slot of its own.
  sections: (item) => (isFlipped(item) ? [{ key: BACK_SLOT, box: box(item) }] : []),
  slotText: (item, key) => (key === BACK_SLOT ? (item.back as RichText | undefined) : undefined),
  withSlotText: (_item, key, text) => (key === BACK_SLOT ? { back: text } : {}),
  styles: ['fill', 'backFill', 'fillOpacity', 'fontSize', 'font', 'align', 'valign'],
  connectable: true,
  button: {
    at(item, p, zoom) {
      if (!showsButton(item, zoom)) return false
      return Math.hypot(p.x - (item.w - BUTTON_INSET / zoom), p.y - (item.h - BUTTON_INSET / zoom)) <= (BUTTON_RADIUS + 2) / zoom
    },
    press(item) {
      turnedAt.set(item.id, performance.now())
      return { flipped: isFlipped(item) ? undefined : true }
    },
  },
}

/** Turns a card to a side at once, with the animation (a find match on its back, W6). */
export function turnedTo(item: BoardItem, back: boolean): Partial<BoardItem> | null {
  if (isFlipped(item) === back) return null
  turnedAt.set(item.id, performance.now())
  return { flipped: back || undefined }
}

export const registerCard = (): void => registerItemType(cardType)
