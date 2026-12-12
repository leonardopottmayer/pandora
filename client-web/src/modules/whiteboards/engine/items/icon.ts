import { brandColor, iconImage, iconPath, isPicture, readableOn, setOf } from '../icons'
import type { BoardItem } from '../model'
import { registerItemType, type DrawEnv, type ItemTypeDefinition } from '../registry'
import { under } from '../shapes/common'
import { drawText } from './drawText'

/** The grid the packs draw on. */
const GRID = 24

const paths = new Map<string, Path2D>()
const path2d = (d: string): Path2D => {
  let p = paths.get(d)
  if (!p) paths.set(d, (p = new Path2D(d)))
  return p
}

const isLogo = (item: BoardItem): boolean => String(item.data.icon).startsWith('simple-icons.')
/** A cloud vendor's icon: a picture in its own colors, nothing to color. */
const isCloudIcon = (item: BoardItem): boolean => isPicture(setOf(item.data.icon))

/**
 * The color an icon is drawn in: a general icon's stroke, a logo's fill; a logo as dark or as light as the board
 * (GitHub's black on the dark theme) takes the ink instead, so it stays seen.
 */
function colorOf(item: BoardItem, logo: boolean, env: DrawEnv): string {
  const style = item.data.style ?? {}
  const color = env.host.color(String((logo ? style.fill : style.stroke) ?? 'black'))
  if (!logo) return color
  return readableOn(color, env.host.color('canvas'), env.host.color('black'))
}

/** An icon, a logo or a cloud icon from a pack: scaled to its box, its label under it. */
export const iconType: ItemTypeDefinition = {
  type: 'icon',
  defaultSize: { w: 64, h: 64 },
  create: ({ icon }) => {
    const name = icon ?? 'lucide.circle'
    // A logo keeps its brand color; its pack is loaded, the icons panel listed it.
    const style = isPicture(setOf(name))
      ? { fontSize: 's' }
      : name.startsWith('simple-icons.')
        ? { fill: brandColor(name) ?? 'black', fontSize: 's' }
        : { stroke: 'black', fontSize: 's' }
    return { icon: name, style, text: [] }
  },
  draw(item, env) {
    const { ctx } = env
    const found = iconPath(item.data.icon)
    if (found === 'missing') {
      // As a missing image: a muted square.
      ctx.fillStyle = env.host.color('muted')
      ctx.globalAlpha = 0.25
      ctx.fillRect(0, 0, item.w, item.h)
      ctx.globalAlpha = 1
    } else if (found !== 'loading' && 'url' in found) {
      // Drawn once decoded; the engine draws again when it is.
      const image = iconImage(found.url)
      if (image) ctx.drawImage(image, 0, 0, item.w, item.h)
    } else if (found !== 'loading') {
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
    isCloudIcon(item) ? ['fontSize', 'font', 'align'] : isLogo(item) ? ['fill', 'fontSize', 'font', 'align'] : ['stroke', 'fontSize', 'font', 'align'],
  keepRatio: true,
}

export const registerIcon = (): void => registerItemType(iconType)
