import type { BoardItem } from '../model'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { LINE_HEIGHT, linesHeight, type Measure, type TextLayoutCache } from '../textLayout'
import { drawText, fillWith, textLayout } from './drawText'

const PADDING = 4

/**
 * Free text: text on the board, no fill unless one is picked. The user sets its width; its height follows its text
 * ({@link textHeight}), which the engine applies after every edit and resize.
 */
export const textType: ItemTypeDefinition = {
  type: 'text',
  styles: ['fill', 'noFill', 'fontSize', 'font', 'align'],
  defaultSize: { w: 240, h: 18 * LINE_HEIGHT + PADDING * 2 },
  create: () => ({ style: { fill: 'none', fontSize: 'm', align: 'left' }, text: [] }),
  draw(item, env) {
    const fill = item.data.style?.fill ?? 'none'
    if (fill !== 'none') fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    drawText(item, textType.textBox(item)!, fill === 'none' ? 'canvas' : fill, env, true)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) }),
  autoHeight: true,
}

/** The height a text item needs for its text at its width: one line at least. */
export function textHeight(item: BoardItem, layout: TextLayoutCache, measure: Measure, family: string): number {
  const box = { x: 0, y: 0, w: Math.max(1, item.w - PADDING * 2), h: Infinity }
  const { lines, size } = textLayout(item, box, layout, measure, family)
  return Math.ceil(Math.max(size * LINE_HEIGHT, linesHeight(lines, size)) + PADDING * 2)
}

export const registerText = (): void => registerItemType(textType)
