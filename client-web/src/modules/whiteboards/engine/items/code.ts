import { CODE_BACKGROUND, CODE_LANGUAGES, codeLines, highlighted, languageOf, scopeColor } from '../highlight'
import type { BoardItem } from '../model'
import { richText } from '../text'
import { registerItemType, type DrawEnv, type ItemTypeDefinition } from '../registry'
import { MONOSPACE } from '../textLayout'

export const CODE_FONT_SIZE = 14
export const CODE_LINE_HEIGHT = 20
/** Room around the code; the top holds the language. */
export const CODE_PADDING = { top: 30, right: 14, bottom: 12, left: 14 }
export const CODE_FONT = `${CODE_FONT_SIZE}px ${MONOSPACE}`
const GUTTER_GAP = 14
const FADE = 24
const MIN_SCREEN_SIZE = 4

const codeOf = (item: BoardItem): string => (typeof item.data.code === 'string' ? item.data.code : '')

/** Whether a color reads as dark (the board's canvas in dark mode). */
function isDarkColor(hex: string): boolean {
  const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(hex)
  if (!m) return false
  const [r, g, b] = m.slice(1).map((c) => parseInt(c, 16))
  return 0.2126 * r + 0.7152 * g + 0.0722 * b < 128
}

/** A block drawn dark: always, or with the board when the board is dark. */
export const isDarkBlock = (item: BoardItem, canvas: string): boolean => item.data.style?.codeTheme === 'dark' || isDarkColor(canvas)

/** The gutter's width for the line numbers, in characters of the code font; 0 without them. */
const gutterChars = (item: BoardItem): number => (item.data.style?.lineNumbers ? String(codeLines(codeOf(item)).length).length : 0)

/** Where the code starts in the block, with the line numbers' gutter when shown. */
export const codeLeft = (item: BoardItem, charWidth: number): number => {
  const chars = gutterChars(item)
  return CODE_PADDING.left + (chars ? chars * charWidth + GUTTER_GAP : 0)
}

/** The height a block needs for its lines. */
export const codeHeight = (code: string): number => CODE_PADDING.top + codeLines(code).length * CODE_LINE_HEIGHT + CODE_PADDING.bottom

/**
 * A code block: monospace code with syntax colors, its language at the top right, line numbers if asked. Its height
 * follows its lines; long lines are cut at the right edge with a fade. Typed in a plain text box.
 */
export const codeType: ItemTypeDefinition = {
  type: 'code',
  defaultSize: { w: 480, h: codeHeight('') },
  create: () => ({ code: '', language: 'plaintext', style: {} }),
  draw(item, env) {
    const { ctx, host } = env
    const dark = isDarkBlock(item, host.color('canvas'))
    ctx.fillStyle = dark ? CODE_BACKGROUND.dark : CODE_BACKGROUND.light
    ctx.beginPath()
    ctx.roundRect(0, 0, item.w, item.h, 8)
    ctx.fill()
    ctx.strokeStyle = dark ? '#3a3a3a' : '#d0d7de'
    ctx.lineWidth = 1 / env.zoom
    ctx.stroke()
    if (CODE_FONT_SIZE * env.zoom < MIN_SCREEN_SIZE) return

    const charWidth = env.measure('M', CODE_FONT)
    const lang = languageOf(item.data.language)
    ctx.font = `11px ${host.fontFamily}`
    ctx.textAlign = 'right'
    ctx.textBaseline = 'middle'
    ctx.fillStyle = scopeColor('comment', dark)
    if (lang !== 'plaintext') ctx.fillText(CODE_LANGUAGES[lang], item.w - CODE_PADDING.right, CODE_PADDING.top / 2)

    const lines = highlighted(codeOf(item), lang)
    const left = codeLeft(item, charWidth)
    const right = item.w - CODE_PADDING.right
    const shown = Math.max(0, Math.floor((item.h - CODE_PADDING.top - CODE_PADDING.bottom) / CODE_LINE_HEIGHT + 0.01))
    ctx.save()
    ctx.beginPath()
    ctx.rect(0, CODE_PADDING.top, right, item.h - CODE_PADDING.top)
    ctx.clip()
    drawLines(item, env, lines.slice(0, shown), left, charWidth, dark)
    ctx.restore()
    const cut = lines.some((line) => line.reduce((n, run) => n + run.text.length, 0) * charWidth > right - left)
    if (cut && !env.lod) fade(ctx, right, item.h, dark)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  // The plain text box the code is typed in covers the code area.
  textBox: (item) => ({ x: CODE_PADDING.left, y: CODE_PADDING.top, w: Math.max(1, item.w - CODE_PADDING.left - CODE_PADDING.right), h: Math.max(1, item.h - CODE_PADDING.top - CODE_PADDING.bottom) }),
  textKey: 'code',
  plainText: true,
  // Edited in the code font, from the top left.
  asText: (item) => ({ ...item, data: { text: richText(codeOf(item)), style: { font: 'mono', fontSize: 's', align: 'left', valign: 'top' } } }),
  styles: ['language', 'lineNumbers', 'codeTheme'],
  autoHeight: true,
  fitHeight: (item) => codeHeight(codeOf(item)),
}

function drawLines(item: BoardItem, env: DrawEnv, lines: ReturnType<typeof highlighted>, left: number, charWidth: number, dark: boolean) {
  const { ctx } = env
  const numbers = gutterChars(item)
  ctx.textBaseline = 'middle'
  lines.forEach((runs, i) => {
    const y = CODE_PADDING.top + i * CODE_LINE_HEIGHT
    if (env.lod) {
      // Zoomed far out: each line a bar in its first color.
      const length = runs.reduce((n, run) => n + run.text.length, 0)
      const indent = runs[0]?.text.match(/^ */)?.[0].length ?? 0
      if (length > indent) {
        ctx.globalAlpha = 0.5
        ctx.fillStyle = scopeColor(runs.find((run) => run.text.trim())?.scope ?? '', dark)
        ctx.fillRect(left + indent * charWidth, y + CODE_LINE_HEIGHT * 0.3, (length - indent) * charWidth, CODE_LINE_HEIGHT * 0.4)
        ctx.globalAlpha = 1
      }
      return
    }
    ctx.font = CODE_FONT
    if (numbers) {
      ctx.textAlign = 'right'
      ctx.fillStyle = scopeColor('comment', dark)
      ctx.fillText(String(i + 1), CODE_PADDING.left + numbers * charWidth, y + CODE_LINE_HEIGHT / 2)
    }
    ctx.textAlign = 'left'
    let x = left
    for (const run of runs) {
      ctx.fillStyle = scopeColor(run.scope, dark)
      ctx.fillText(run.text, x, y + CODE_LINE_HEIGHT / 2)
      x += run.text.length * charWidth
    }
  })
}

/** Fades the code out before the right edge, in steps (the SVG export has no gradients). */
function fade(ctx: CanvasRenderingContext2D, right: number, h: number, dark: boolean) {
  ctx.fillStyle = dark ? CODE_BACKGROUND.dark : CODE_BACKGROUND.light
  const steps = 6
  for (let i = 0; i < steps; i++) {
    ctx.globalAlpha = (i + 1) / steps
    ctx.fillRect(right - FADE + (i * FADE) / steps, CODE_PADDING.top, FADE / steps, h - CODE_PADDING.top - CODE_PADDING.bottom)
  }
  ctx.globalAlpha = 1
}

export const registerCode = (): void => registerItemType(codeType)
