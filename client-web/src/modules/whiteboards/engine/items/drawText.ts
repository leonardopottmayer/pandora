import type { Rect } from '../geometry'
import type { BoardItem, RichText } from '../model'
import type { DrawEnv } from '../registry'
import { fontOf, fontSizeOf, LINE_HEIGHT } from '../textLayout'

const MIN_SCREEN_SIZE = 4

/** Draws an item's text centered in `box` (the item's frame). Zoomed far out, the lines become bars. */
export function drawText(item: BoardItem, box: Rect, env: DrawEnv): void {
  const text = item.text as RichText | undefined
  if (!text?.length) return
  const size = fontSizeOf(item.style)
  // Under 4 px on screen a line is not even a readable bar: skip it (this keeps a whole zoomed-out board fast).
  if (size * env.zoom < MIN_SCREEN_SIZE) return
  const font = fontOf(size, env.host.fontFamily)
  const lines = env.layout.lines(text, box.w, font, env.measure)
  const lineHeight = size * LINE_HEIGHT
  const height = Math.min(lines.length * lineHeight, box.h)
  const fit = Math.max(1, Math.floor(box.h / lineHeight))
  const shown = lines.slice(0, fit)
  let y = box.y + (box.h - height) / 2
  const { ctx } = env
  ctx.fillStyle = env.host.color('ink')
  if (env.lod) {
    ctx.globalAlpha = 0.35
    for (const line of shown) {
      const w = Math.min(box.w, env.measure(line, font))
      ctx.fillRect(box.x + (box.w - w) / 2, y + lineHeight * 0.3, w, lineHeight * 0.4)
      y += lineHeight
    }
    ctx.globalAlpha = 1
    return
  }
  ctx.font = font
  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'
  for (const line of shown) {
    ctx.fillText(line, box.x + box.w / 2, y + lineHeight / 2)
    y += lineHeight
  }
}
