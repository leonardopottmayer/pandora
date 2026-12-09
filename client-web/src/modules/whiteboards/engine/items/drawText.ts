import type { Rect } from '../geometry'
import type { EngineHost } from '../host'
import type { BoardItem, RichText, TextMark } from '../model'
import { textKeyOf, type DrawEnv } from '../registry'
import { alignOf, familyOf, fontSizeOf, isAutoSize, LINE_HEIGHT, valignOf, type Line, type Measure, type TextLayoutCache } from '../textLayout'

const MIN_SCREEN_SIZE = 4

/** The text's color on a fill: dark on light fills, light on dark ones, whatever the theme (spec Q2). */
export function inkOn(color: EngineHost['color'], fill: string): string {
  const hex = color(fill)
  const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(hex)
  if (!m) return color('ink')
  const [r, g, b] = m.slice(1).map((c) => {
    const v = parseInt(c, 16) / 255
    return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4
  })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b > 0.18 ? color('ink') : color('inkOnDark')
}

/** The link color that reads on the same fill as `ink`. */
export const linkOn = (color: EngineHost['color'], ink: string): string => color(ink === color('ink') ? 'link' : 'linkOnDark')

/**
 * An item's text (its main text, or `text` given: a section's) laid out in its box (the item's frame), from the shared
 * cache, with the size it is drawn at: its own, or the one that fits when `auto` (W1 D3). `family` is the board's.
 */
export function textLayout(
  item: BoardItem,
  box: Rect,
  layout: TextLayoutCache,
  measure: Measure,
  family: string,
  text = item[textKeyOf(item)] as RichText | undefined,
): { lines: Line[]; size: number } {
  const size = fontSizeOf(item.style)
  if (!Array.isArray(text) || !text.length) return { lines: [], size }
  const o = { width: box.w, height: box.h, size, family: familyOf(item.style, family), align: alignOf(item.style) }
  return isAutoSize(item.style) ? layout.fitted(text, o, measure) : { lines: layout.lines(text, o, measure), size }
}

export const textLines = (...args: Parameters<typeof textLayout>): Line[] => textLayout(...args).lines

/** Where the first line starts: at the top, the middle or the bottom of the box (W1), or the top when `top`. */
const firstLineY = (item: BoardItem, box: Rect, height: number, top: boolean): number => {
  const valign = top ? 'top' : valignOf(item.style)
  return valign === 'top' ? box.y : valign === 'bottom' ? box.y + box.h - height : box.y + (box.h - height) / 2
}

/** Fills the current path, or `rect`, with `fill` at the item's fill opacity (W1 D5); text and lines stay solid. */
export function fillWith(item: BoardItem, env: DrawEnv, fill: string, rect?: Rect): void {
  const { ctx } = env
  const opacity = (item.style as { fillOpacity?: number } | undefined)?.fillOpacity
  const alpha = ctx.globalAlpha
  if (typeof opacity === 'number' && opacity < 1) ctx.globalAlpha = alpha * Math.max(0.1, opacity)
  ctx.fillStyle = env.host.color(fill)
  if (rect) ctx.fillRect(rect.x, rect.y, rect.w, rect.h)
  else ctx.fill()
  ctx.globalAlpha = alpha
}

const attr = (marks: TextMark[], type: string, key: string): string | null => {
  const value = marks.find((m) => m.type === type)?.attrs?.[key]
  return typeof value === 'string' ? value : null
}

const has = (marks: TextMark[], type: string) => marks.some((m) => m.type === type)

/**
 * Draws an item's text (its main text, or `text` given: a section's) in `box` (the item's frame) on `fill`, placed by
 * its vertical alignment or from the `top`. Zoomed far out, lines become bars.
 */
export function drawText(item: BoardItem, box: Rect, fill: string, env: DrawEnv, text?: RichText, top = false): void {
  // Under 4 px on screen a line is not even a readable bar: skip it (this keeps a whole zoomed-out board fast). An
  // `auto` text is never larger than its own size, so the check holds before laying it out.
  if (fontSizeOf(item.style) * env.zoom < MIN_SCREEN_SIZE) return
  const { lines, size } = textLayout(item, box, env.layout, env.measure, env.host.fontFamily, text ?? (item[textKeyOf(item)] as RichText | undefined))
  if (!lines.length || size * env.zoom < MIN_SCREEN_SIZE) return
  const lineHeight = size * LINE_HEIGHT
  let y = firstLineY(item, box, lines.length * lineHeight, top)
  const { ctx, host } = env
  const ink = inkOn(host.color, fill)
  const linkColor = linkOn(host.color, ink)

  if (env.lod) {
    ctx.fillStyle = ink
    ctx.globalAlpha = 0.35
    for (const line of lines) {
      const first = line.segments[0]
      const last = line.segments[line.segments.length - 1]
      if (first) ctx.fillRect(box.x + first.x, y + lineHeight * 0.3, last.x + last.width - first.x, lineHeight * 0.4)
      y += lineHeight
    }
    ctx.globalAlpha = 1
    return
  }

  ctx.textAlign = 'left'
  ctx.textBaseline = 'middle'
  const thickness = Math.max(1, size / 14)
  for (const line of lines) {
    const middle = y + lineHeight / 2
    if (line.marker) {
      ctx.font = line.marker.font
      ctx.fillStyle = ink
      ctx.fillText(line.marker.text, box.x + line.marker.x, middle)
    }
    for (const s of line.segments) {
      const x = box.x + s.x
      const highlight = attr(s.marks, 'highlight', 'color')
      const code = has(s.marks, 'code')
      if (highlight || code) {
        ctx.fillStyle = highlight ? host.color(highlight) : 'rgba(127, 127, 127, 0.22)'
        ctx.fillRect(x, y + lineHeight * 0.1, s.width, lineHeight * 0.8)
      }
      const link = has(s.marks, 'link')
      const color = attr(s.marks, 'color', 'color')
      ctx.fillStyle = color ? host.color(color) : link ? linkColor : ink
      ctx.font = s.font
      ctx.fillText(s.text, x, middle)
      if (link || has(s.marks, 'underline')) ctx.fillRect(x, middle + size * 0.38, s.width, thickness)
      if (has(s.marks, 'strike')) ctx.fillRect(x, middle - thickness / 2, s.width, thickness)
    }
    y += lineHeight
  }
}

/** The link under a point of the item's frame, if any. */
export function linkAt(item: BoardItem, box: Rect, local: { x: number; y: number }, layout: TextLayoutCache, measure: Measure, family: string): string | null {
  const { lines, size } = textLayout(item, box, layout, measure, family)
  const lineHeight = size * LINE_HEIGHT
  const top = firstLineY(item, box, lines.length * lineHeight, false)
  const line = lines[Math.floor((local.y - top) / lineHeight)]
  const s = line?.segments.find((seg) => local.x >= box.x + seg.x && local.x <= box.x + seg.x + seg.width)
  return s ? attr(s.marks, 'link', 'href') : null
}
