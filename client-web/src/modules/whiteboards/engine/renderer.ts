import { bounds, corners, type Point, type Rect } from './geometry'
import type { EngineHost } from './host'
import { ImageCache } from './images'
import { isLocked, type BoardItem } from './model'
import { itemType, MAIN_SLOT, textKeyOf, type DrawEnv } from './registry'
import type { ItemStore } from './store'
import { TextLayoutCache, type Measure } from './textLayout'
import type { Guide } from './tools/arrange'
import type { Viewport } from './viewport'

/** Under this zoom, items draw cheap (spec §6, level of detail). */
export const LOD_ZOOM = 0.3

export const HANDLE_SIZE = 8
/** How near a connection dot the pointer must be to grab it, in screen pixels. */
export const ANCHOR_HIT = 8
export const ROTATE_OFFSET = 24

export type Handle = 'nw' | 'n' | 'ne' | 'e' | 'se' | 's' | 'sw' | 'w' | 'rotate'

/** Where each handle sits as a fraction of the item's width and height (before rotation). */
export const HANDLE_SPOTS: Record<Exclude<Handle, 'rotate'>, [number, number]> = {
  nw: [0, 0], n: [0.5, 0], ne: [1, 0], e: [1, 0.5], se: [1, 1], s: [0.5, 1], sw: [0, 1], w: [0, 0.5],
}

export interface OverlayState {
  /** Items drawn on the top layer (being dragged), left out of the scene meanwhile. */
  live: BoardItem[]
  selected: BoardItem[]
  /** Draw handles: one item selected and nothing in progress. */
  handles: boolean
  hover: BoardItem | null
  /** A rectangle being drawn (marquee or a new item), in board units. */
  marquee: Rect | null
  /** Connection dots to show, in board units. */
  anchors: Point[]
  /** The item a connector being dragged would attach to, or the frame a moved selection lands in. */
  target: BoardItem | null
  /** Snapping guides, in board units. */
  guides: Guide[]
  /** Images being uploaded: grey boxes with their progress (0 to 1), in board units. */
  uploads: (Rect & { progress: number })[]
  /** The item being resized: its width and height show beside it (W1). */
  sizing: BoardItem | null
  /** A selected connector's bend handles (W2), in board units: its waypoints, and the middles of its stretches. */
  bends: { at: Point; waypoint: number | null }[]
  /** What a click on the hovered dot would add (W2 quick add), drawn faded. */
  ghosts: BoardItem[]
}

/**
 * Two stacked canvases (spec §6): the scene, redrawn only when it changes, and the interaction layer on top
 * (selection, handles, marquee, the items being dragged), redrawn on every pointer move.
 */
export class Renderer {
  readonly scene: HTMLCanvasElement
  readonly overlay: HTMLCanvasElement
  readonly layout = new TextLayoutCache()
  readonly measure: Measure
  readonly images: ImageCache
  width = 0
  height = 0
  private dpr = 1
  private sceneCtx: CanvasRenderingContext2D
  private overlayCtx: CanvasRenderingContext2D
  /** The item and text slot the HTML editor shows meanwhile; drawn without that text. */
  editing: { id: string; slot: string } | null = null
  /** The board's background color (W1 D4); the theme's canvas when null. */
  background: string | null = null
  /** Whether connectors jump over the ones below where they cross (W2 D4). */
  lineJumps = false

  private readonly host: EngineHost

  constructor(container: HTMLElement, host: EngineHost, onImage: () => void) {
    this.host = host
    this.images = new ImageCache((id, size) => host.image(id, size), onImage)
    this.scene = layer(container)
    this.overlay = layer(container)
    this.sceneCtx = this.scene.getContext('2d')!
    this.overlayCtx = this.overlay.getContext('2d')!
    const measureCtx = document.createElement('canvas').getContext('2d')!
    // Setting the context's font is the slow part of measuring: set it only when it changes.
    let current = ''
    this.measure = (text, font) => {
      if (current !== font) measureCtx.font = current = font
      return measureCtx.measureText(text).width
    }
  }

  resize(width: number, height: number, dpr: number): void {
    this.width = width
    this.height = height
    this.dpr = dpr
    for (const canvas of [this.scene, this.overlay]) {
      canvas.width = Math.round(width * dpr)
      canvas.height = Math.round(height * dpr)
      canvas.style.width = `${width}px`
      canvas.style.height = `${height}px`
    }
  }

  drawScene(store: ItemStore, view: Viewport, hidden: Set<string>): void {
    const ctx = this.sceneCtx
    ctx.setTransform(1, 0, 0, 1, 0, 0)
    ctx.fillStyle = this.host.color(this.background ?? 'canvas')
    ctx.fillRect(0, 0, this.scene.width, this.scene.height)
    this.drawGrid(ctx, view)
    this.toBoard(ctx, view)
    const env = this.env(ctx, view)
    if (this.lineJumps) env.under = (item) => store.inRect(bounds(item)).filter((other) => other.type === item.type && other.z < item.z)
    for (const item of store.inRect(view.visible(this.width, this.height))) {
      if (!hidden.has(item.id)) this.drawItem(item, env)
    }
  }

  drawOverlay(view: Viewport, state: OverlayState): void {
    const ctx = this.overlayCtx
    ctx.setTransform(1, 0, 0, 1, 0, 0)
    ctx.clearRect(0, 0, this.overlay.width, this.overlay.height)
    if (state.live.length || state.ghosts.length) {
      this.toBoard(ctx, view)
      const env = this.env(ctx, view)
      state.live.forEach((item) => this.drawItem(item, env))
      ctx.globalAlpha = 0.4
      state.ghosts.forEach((item) => this.drawItem(item, env))
      ctx.globalAlpha = 1
    }

    ctx.setTransform(this.dpr, 0, 0, this.dpr, 0, 0)
    const accent = this.host.color('selection')
    for (const upload of state.uploads) {
      const r = view.rectToScreen(upload)
      ctx.fillStyle = this.host.color('muted')
      ctx.globalAlpha = 0.25
      ctx.fillRect(r.x, r.y, r.w, r.h)
      ctx.globalAlpha = 1
      ctx.fillStyle = accent
      ctx.fillRect(r.x, r.y + r.h - 4, r.w * upload.progress, 4)
    }
    ctx.strokeStyle = accent
    if (state.hover && !state.selected.some((s) => s.id === state.hover!.id)) {
      ctx.lineWidth = 1
      this.outline(ctx, view, state.hover)
    }
    if (state.target) {
      ctx.lineWidth = 2
      this.outline(ctx, view, state.target)
    }
    ctx.lineWidth = 1.5
    state.selected.forEach((item) => this.outline(ctx, view, item))
    if (state.handles && state.selected.length === 1) this.drawHandles(ctx, view, state.selected[0])
    for (const bend of state.bends) {
      const at = view.toScreen(bend.at)
      ctx.beginPath()
      ctx.arc(at.x, at.y, bend.waypoint != null ? 4.5 : 3.5, 0, Math.PI * 2)
      ctx.fillStyle = bend.waypoint != null ? accent : this.host.color('canvas')
      ctx.fill()
      ctx.stroke()
    }
    for (const item of state.selected) if (isLocked(item)) this.drawLock(ctx, view, item)
    if (state.sizing) this.drawSize(ctx, view, state.sizing)
    ctx.fillStyle = this.host.color('canvas')
    ctx.lineWidth = 1.5
    for (const p of state.anchors) {
      const at = view.toScreen(p)
      ctx.beginPath()
      ctx.arc(at.x, at.y, 4.5, 0, Math.PI * 2)
      ctx.fill()
      ctx.stroke()
    }
    ctx.lineWidth = 1
    for (const guide of state.guides) {
      const a = view.toScreen({ x: guide.x1, y: guide.y1 })
      const b = view.toScreen({ x: guide.x2, y: guide.y2 })
      ctx.beginPath()
      ctx.moveTo(a.x, a.y)
      ctx.lineTo(b.x, b.y)
      ctx.stroke()
    }
    if (state.marquee) {
      const r = view.rectToScreen(state.marquee)
      ctx.globalAlpha = 0.08
      ctx.fillStyle = accent
      ctx.fillRect(r.x, r.y, r.w, r.h)
      ctx.globalAlpha = 1
      ctx.lineWidth = 1
      ctx.strokeRect(r.x + 0.5, r.y + 0.5, r.w, r.h)
    }
  }

  /** Where each handle of an item is on screen. */
  handlePoints(view: Viewport, item: BoardItem): Record<Handle, Point> {
    const pts = corners(item).map((p) => view.toScreen(p))
    const lerp = (a: Point, b: Point, t: number) => ({ x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t })
    const spot = ([fx, fy]: [number, number]) => lerp(lerp(pts[0], pts[1], fx), lerp(pts[3], pts[2], fx), fy)
    const top = spot([0.5, 0])
    const bottom = spot([0.5, 1])
    const len = Math.hypot(top.x - bottom.x, top.y - bottom.y) || 1
    const result = {} as Record<Handle, Point>
    for (const [name, at] of Object.entries(HANDLE_SPOTS)) result[name as Handle] = spot(at)
    result.rotate = { x: top.x + ((top.x - bottom.x) / len) * ROTATE_OFFSET, y: top.y + ((top.y - bottom.y) / len) * ROTATE_OFFSET }
    return result
  }

  private drawHandles(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const ends = itemType(item.type).ends?.(item)
    const points = ends ? { from: view.toScreen(ends[0]), to: view.toScreen(ends[1]) } : this.handlePoints(view, item)
    ctx.fillStyle = this.host.color('canvas')
    ctx.lineWidth = 1.5
    for (const [name, p] of Object.entries(points)) {
      if (name === 'rotate' && itemType(item.type).fixedRotation) continue
      ctx.beginPath()
      if (name === 'rotate' || ends) ctx.arc(p.x, p.y, HANDLE_SIZE / 2 + 1, 0, Math.PI * 2)
      else ctx.rect(p.x - HANDLE_SIZE / 2, p.y - HANDLE_SIZE / 2, HANDLE_SIZE, HANDLE_SIZE)
      ctx.fill()
      ctx.stroke()
    }
  }

  /** A small padlock at a locked item's top-right corner (W1 D2). */
  private drawLock(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const corner = view.toScreen(corners(item)[1])
    const x = corner.x + 6
    const y = corner.y - 16
    ctx.save()
    ctx.fillStyle = this.host.color('selection')
    ctx.strokeStyle = this.host.color('selection')
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.arc(x + 5, y + 6, 3.2, Math.PI, 0)
    ctx.stroke()
    ctx.fillRect(x, y + 6, 10, 8)
    ctx.restore()
  }

  /** `w × h` in board units under the item being resized. */
  private drawSize(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const box = view.rectToScreen({ x: item.x, y: item.y, w: item.w, h: item.h })
    const text = `${Math.round(item.w)} × ${Math.round(item.h)}`
    ctx.save()
    ctx.font = `12px ${this.host.fontFamily}`
    const w = ctx.measureText(text).width + 12
    const x = box.x + box.w / 2 - w / 2
    const y = box.y + box.h + 10
    ctx.fillStyle = this.host.color('selection')
    ctx.beginPath()
    ctx.roundRect(x, y, w, 20, 4)
    ctx.fill()
    ctx.fillStyle = '#ffffff'
    ctx.textBaseline = 'middle'
    ctx.fillText(text, x + 6, y + 10)
    ctx.restore()
  }

  /** The item's box, or its own line (a connector), on screen. */
  private outline(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const line = itemType(item.type).outline?.(item)
    const pts = (line ?? corners(item)).map((p) => view.toScreen(p))
    ctx.beginPath()
    pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)))
    if (!line) ctx.closePath()
    ctx.stroke()
  }

  private drawItem(item: BoardItem, env: DrawEnv) {
    drawItem(item.id === this.editing?.id ? withoutText(item, this.editing.slot) : item, env)
  }

  /** Dots every few board units, spaced so they stay at least 20 px apart, fading as they get dense. */
  private drawGrid(ctx: CanvasRenderingContext2D, view: Viewport) {
    let step = 40
    while (step * view.zoom < 20) step *= 2
    const visible = view.visible(this.width, this.height)
    const size = Math.max(1, 1.5 * this.dpr)
    ctx.fillStyle = this.host.color('grid')
    ctx.globalAlpha = Math.min(1, (step * view.zoom) / 40)
    for (let x = Math.ceil(visible.x / step) * step; x < visible.x + visible.w; x += step) {
      for (let y = Math.ceil(visible.y / step) * step; y < visible.y + visible.h; y += step) {
        ctx.fillRect((x - view.x) * view.zoom * this.dpr - size / 2, (y - view.y) * view.zoom * this.dpr - size / 2, size, size)
      }
    }
    ctx.globalAlpha = 1
  }

  private toBoard(ctx: CanvasRenderingContext2D, view: Viewport) {
    const s = view.zoom * this.dpr
    ctx.setTransform(s, 0, 0, s, -view.x * s, -view.y * s)
  }

  private env(ctx: CanvasRenderingContext2D, view: Viewport): DrawEnv {
    return {
      ctx, host: this.host, zoom: view.zoom, dpr: this.dpr, images: this.images, lod: view.zoom < LOD_ZOOM, layout: this.layout, measure: this.measure,
    }
  }
}

/** Draws an item in its place: the context is moved and turned into the item's frame first. */
export function drawItem(item: BoardItem, env: DrawEnv): void {
  const { ctx } = env
  ctx.save()
  ctx.translate(item.x + item.w / 2, item.y + item.h / 2)
  if (item.rotation) ctx.rotate((item.rotation * Math.PI) / 180)
  ctx.translate(-item.w / 2, -item.h / 2)
  itemType(item.type).draw(item, env)
  ctx.restore()
}

function layer(container: HTMLElement): HTMLCanvasElement {
  const canvas = document.createElement('canvas')
  canvas.style.position = 'absolute'
  canvas.style.inset = '0'
  canvas.style.display = 'block'
  container.appendChild(canvas)
  return canvas
}

/** The item without one of its texts: the main one, or a section. */
function withoutText(item: BoardItem, slot: string): BoardItem {
  if (slot === MAIN_SLOT) return { ...item, [textKeyOf(item)]: [] }
  return { ...item, sections: { ...(item.sections as Record<string, unknown> | undefined), [slot]: [] } }
}
