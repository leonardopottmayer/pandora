import type { BoardItem } from '../../model'
import { registerItemType, type ItemTypeDefinition } from '../../registry'
import { LINE_HEIGHT, type Measure, type TextLayoutCache } from '../../textLayout'
import { drawText, fillWith, textLayout } from '../drawText'

const PADDING = 4

/**
 * Free text (W1 D1): text on the board, no fill unless one is picked. The user sets its width; its height follows its
 * text ({@link textHeight}), which the engine applies after every edit, restyle and resize.
 */
export const textType: ItemTypeDefinition = {
  type: 'text',
  defaultSize: { w: 240, h: 18 * LINE_HEIGHT + PADDING * 2 },
  create: () => ({ style: { fill: 'none', fontSize: 'm', align: 'left' }, text: [] }),
  draw(item, env) {
    const fill = (item.style as { fill?: string } | undefined)?.fill ?? 'none'
    if (fill !== 'none') fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    drawText(item, textType.textBox(item)!, fill === 'none' ? 'canvas' : fill, env, undefined, true)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) }),
  styles: ['fill', 'fillOpacity', 'fontSize', 'font', 'align'],
  connectable: true,
  autoHeight: true,
}

/** The height a text item needs for its text at its width: one line at least. */
export function textHeight(item: BoardItem, layout: TextLayoutCache, measure: Measure, family: string): number {
  const box = { x: 0, y: 0, w: Math.max(1, item.w - PADDING * 2), h: Infinity }
  const { lines, size } = textLayout({ ...item, style: { ...(item.style as object), fontSize: fixedSize(item) } }, box, layout, measure, family)
  return Math.ceil(Math.max(1, lines.length) * size * LINE_HEIGHT + PADDING * 2)
}

/** A text item grows instead of shrinking: `auto` reads as `m`. */
const fixedSize = (item: BoardItem): string => {
  const size = (item.style as { fontSize?: string } | undefined)?.fontSize
  return !size || size === 'auto' ? 'm' : size
}

export const registerText = (): void => registerItemType(textType)
