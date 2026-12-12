import type { TextBlock } from '../text'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { lineHeightOf, linesHeight, LINE_HEIGHT, fontSizeOf } from '../textLayout'
import type { BoardItem, ItemData } from '../model'
import { drawText, fillWith, textLayout } from './drawText'

/** The page's margin around its text. */
const PADDING = 32

const box = (item: BoardItem) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) })

const block = (type: string, text: string, props?: Record<string, unknown>): TextBlock => ({ type, ...(props ? { props } : {}), content: text ? [{ text }] : [] })

/** The text with its `n`th to-do (counted in order, nested ones included) ticked or unticked. */
export function toggleTodo(text: TextBlock[], n: number): TextBlock[] {
  let seen = 0
  const walk = (blocks: TextBlock[]): TextBlock[] =>
    blocks.map((b) => {
      let next = b
      if (b.type === 'todo' && seen++ === n) next = { ...b, props: { ...(b.props as object), checked: !(b.props as { checked?: boolean } | undefined)?.checked } }
      return Array.isArray(b.children) ? { ...next, children: walk(b.children) } : next
    })
  return walk(text)
}

/**
 * A document on the board: a page of rich text with headings, lists, to-dos, quotes and dividers, its height following
 * the text. A click on a to-do's box ticks it.
 */
export const docType: ItemTypeDefinition = {
  type: 'doc',
  styles: ['fill', 'fontSize', 'font', 'align'],
  defaultSize: { w: 560, h: 320 },
  create: () => ({
    style: { fill: 'white', fontSize: 's', align: 'left' },
    text: [block('heading', 'Document', { level: 1 }), block('paragraph', ''), block('todo', '', { checked: false })],
  }),
  draw(item, env) {
    const { ctx } = env
    const fill = item.data.style?.fill ?? 'white'
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    ctx.strokeStyle = env.host.color('muted')
    ctx.lineWidth = 1 / env.zoom
    ctx.strokeRect(0, 0, item.w, item.h)
    drawText(item, box(item), fill, env, true)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: box,
  autoHeight: true,
  fixedRotation: true,
  fitHeight(item, fit) {
    const { lines, size } = textLayout(item, { ...box(item), h: Infinity }, fit.layout, fit.measure, fit.family)
    return Math.ceil(Math.max(size * LINE_HEIGHT, linesHeight(lines, size)) + PADDING * 2)
  },
  click(item, local, fit): ItemData | null {
    const text = item.data.text
    if (!Array.isArray(text)) return null
    const { lines, size } = textLayout(item, box(item), fit.layout, fit.measure, fit.family)
    let y = PADDING
    for (const line of lines) {
      const h = lineHeightOf(line, size)
      if (line.todo !== undefined && line.marker && local.y >= y && local.y < y + h) {
        const x = PADDING + line.marker.x
        return local.x >= x - 4 && local.x <= x + fontSizeOf(item.data.style) + 4 ? { ...item.data, text: toggleTodo(text, line.todo) } : null
      }
      y += h
    }
    return null
  },
}

export const registerDoc = (): void => registerItemType(docType)
