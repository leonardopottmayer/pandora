import { union, type Point, type Rect } from './geometry'
import type { EngineHost } from './host'
import { itemType } from './registry'
import type { ItemStore } from './store'

export const MINIMAP_WIDTH = 200
export const MINIMAP_HEIGHT = 140
/** How often it may redraw, in milliseconds: a few times a second, never in the pan's own frame. */
const THROTTLE = 200
const PAD = 6

/** Where the whole board (and the view) sits in the minimap: scale and offset. */
export function minimapFit(world: Rect, width = MINIMAP_WIDTH, height = MINIMAP_HEIGHT): { scale: number; x: number; y: number } {
  const scale = Math.min((width - PAD * 2) / Math.max(1, world.w), (height - PAD * 2) / Math.max(1, world.h))
  return { scale, x: (width - world.w * scale) / 2 - world.x * scale, y: (height - world.h * scale) / 2 - world.y * scale }
}

/** The board point under a point of the minimap. */
export const minimapToBoard = (p: Point, fit: { scale: number; x: number; y: number }): Point => ({
  x: (p.x - fit.x) / fit.scale,
  y: (p.y - fit.y) / fit.scale,
})

/**
 * A small view of the whole board in the bottom-right corner: items as boxes in their fill colors, the
 * visible area as a rectangle. Clicking or dragging on it centers the view there.
 */
export class Minimap {
  readonly canvas: HTMLCanvasElement
  private timer = 0
  private fit = { scale: 1, x: 0, y: 0 }
  private readonly store: ItemStore
  private readonly host: EngineHost
  private readonly visible: () => Rect
  private readonly centerOn: (p: Point) => void

  constructor(container: HTMLElement, store: ItemStore, host: EngineHost, visible: () => Rect, centerOn: (p: Point) => void) {
    this.store = store
    this.host = host
    this.visible = visible
    this.centerOn = centerOn
    const canvas = (this.canvas = document.createElement('canvas'))
    const dpr = window.devicePixelRatio || 1
    canvas.width = MINIMAP_WIDTH * dpr
    canvas.height = MINIMAP_HEIGHT * dpr
    Object.assign(canvas.style, {
      position: 'absolute', right: '16px', bottom: '64px', width: `${MINIMAP_WIDTH}px`, height: `${MINIMAP_HEIGHT}px`,
      borderRadius: '8px', boxShadow: '0 1px 4px rgba(0, 0, 0, 0.2)', cursor: 'pointer',
    })
    const move = (e: PointerEvent) => {
      e.stopPropagation()
      const r = canvas.getBoundingClientRect()
      this.centerOn(minimapToBoard({ x: e.clientX - r.left, y: e.clientY - r.top }, this.fit))
    }
    canvas.addEventListener('pointerdown', (e) => {
      canvas.setPointerCapture(e.pointerId)
      move(e)
    })
    canvas.addEventListener('pointermove', (e) => {
      if (canvas.hasPointerCapture(e.pointerId)) move(e)
    })
    canvas.addEventListener('pointerup', (e) => e.stopPropagation())
    canvas.addEventListener('wheel', (e) => e.stopPropagation())
    container.appendChild(canvas)
    this.draw()
  }

  /** The board or the view changed: redraw soon. */
  invalidate(): void {
    if (!this.timer) this.timer = window.setTimeout(() => this.draw(), THROTTLE)
  }

  destroy(): void {
    clearTimeout(this.timer)
    this.canvas.remove()
  }

  private draw() {
    this.timer = 0
    const ctx = this.canvas.getContext('2d')
    if (!ctx) return
    const dpr = this.canvas.width / MINIMAP_WIDTH
    const view = this.visible()
    // Boxes only: connectors and groups have none of their own.
    const items = this.store.all().filter((item) => !itemType(item.type).place)
    const world = union([view, ...items.map((item) => this.store.box(item.id)!)])!
    const fit = (this.fit = minimapFit(world))
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0)
    ctx.fillStyle = this.host.color('canvas')
    ctx.fillRect(0, 0, MINIMAP_WIDTH, MINIMAP_HEIGHT)
    ctx.setTransform(dpr * fit.scale, 0, 0, dpr * fit.scale, dpr * fit.x, dpr * fit.y)
    ctx.lineWidth = 1 / fit.scale
    for (const item of items) {
      const box = this.store.box(item.id)!
      const style: { fill?: string; stroke?: string } = item.data.style ?? {}
      if (itemType(item.type).container === 'frame') {
        ctx.strokeStyle = this.host.color('muted')
        ctx.strokeRect(box.x, box.y, box.w, box.h)
        continue
      }
      const fill = style.fill && style.fill !== 'none' ? style.fill : undefined
      ctx.fillStyle = this.host.color(fill ?? style.stroke ?? 'muted')
      ctx.fillRect(box.x, box.y, box.w, box.h)
    }
    ctx.strokeStyle = this.host.color('selection')
    ctx.lineWidth = 1.5 / fit.scale
    ctx.strokeRect(view.x, view.y, view.w, view.h)
  }
}
