import { brandColor, iconPath } from '../../icons'
import { registerItemType, type DrawEnv, type ItemTypeDefinition } from '../../registry'
import type { BoardItem } from '../../model'
import { under } from '../../shapes/common'
import { drawText } from '../drawText'

/** The grid the sets draw on. */
const GRID = 24

const paths = new Map<string, Path2D>()
const path2d = (d: string): Path2D => {
  let p = paths.get(d)
  if (!p) paths.set(d, (p = new Path2D(d)))
  return p
}

/** How light a `#rrggbb` color is, 0 to 1; NaN for anything else. */
function lightness(color: string): number {
  const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(color)
  if (!m) return NaN
  const [r, g, b] = m.slice(1).map((x) => parseInt(x, 16) / 255)
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

/**
 * The color an icon is drawn in (D4): a general icon's stroke (black, ink in either theme, when none), a logo's fill;
 * a logo as dark or as light as the board (GitHub's black on the dark theme) takes the ink instead, so it stays seen.
 */
function colorOf(item: BoardItem, logo: boolean, env: DrawEnv): string {
  const style = (item.style ?? {}) as { fill?: string; stroke?: string }
  const color = env.host.color((logo ? style.fill : style.stroke) ?? 'black')
  if (!logo) return color
  const near = Math.abs(lightness(color) - lightness(env.host.color('canvas')))
  return near < 0.12 ? env.host.color('black') : color
}

/** An icon or a logo (W4 D1): its paths scaled to its box, its label under it. */
export const iconType: ItemTypeDefinition = {
  type: 'icon',
  defaultSize: { w: 64, h: 64 },
  create: ({ icon }) => {
    const logo = typeof icon === 'string' && icon.startsWith('simple:')
    // A logo stores its brand color (D4); its set is loaded, the icons section listed it.
    const style = logo ? { fill: brandColor(icon as string) ?? 'black', fontSize: 's' } : { stroke: 'black', fontSize: 's' }
    return { icon: icon ?? 'lucide:circle', style, text: [] }
  },
  draw(item, env) {
    const { ctx } = env
    const found = iconPath(item.icon)
    if (found === 'loading') return
    if (found === 'missing') {
      // As a missing image (spec Q5): a muted square.
      ctx.fillStyle = env.host.color('muted')
      ctx.globalAlpha = 0.25
      ctx.fillRect(0, 0, item.w, item.h)
      ctx.globalAlpha = 1
    } else {
      ctx.save()
      ctx.scale(item.w / GRID, item.h / GRID)
      const color = colorOf(item, found.logo, env)
      // The SVG export writes path data as it is; the canvas draws a cached Path2D.
      const svg = 'pathData' in ctx ? (ctx as unknown as { pathData(d: string): void }) : null
      if (svg) {
        ctx.beginPath()
        svg.pathData(found.d)
      }
      if (found.logo) {
        ctx.fillStyle = color
        if (svg) ctx.fill()
        else ctx.fill(path2d(found.d))
      } else {
        ctx.strokeStyle = color
        ctx.lineWidth = 2
        ctx.lineCap = ctx.lineJoin = 'round'
        if (svg) ctx.stroke()
        else ctx.stroke(path2d(found.d))
      }
      ctx.restore()
    }
    drawText(item, under(item.w, item.h), 'canvas', env)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => under(item.w, item.h),
  styles: ['fill', 'stroke', 'fontSize', 'font', 'align'],
  stylesFor: (item) =>
    typeof item.icon === 'string' && item.icon.startsWith('simple:') ? ['fill', 'fontSize', 'font', 'align'] : ['stroke', 'fontSize', 'font', 'align'],
  connectable: true,
  keepRatio: true,
}

export const registerIcon = (): void => registerItemType(iconType)
