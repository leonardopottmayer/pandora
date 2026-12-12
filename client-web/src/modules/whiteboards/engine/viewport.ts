import type { Point, Rect } from './geometry'

export const MIN_ZOOM = 0.05
export const MAX_ZOOM = 8

const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value))

/** Where the board sits on screen: screen = (board - origin) * zoom, in CSS pixels. */
export class Viewport {
  x = 0
  y = 0
  zoom = 1

  toBoard(screen: Point): Point {
    return { x: screen.x / this.zoom + this.x, y: screen.y / this.zoom + this.y }
  }

  toScreen(board: Point): Point {
    return { x: (board.x - this.x) * this.zoom, y: (board.y - this.y) * this.zoom }
  }

  rectToScreen(r: Rect): Rect {
    const p = this.toScreen(r)
    return { x: p.x, y: p.y, w: r.w * this.zoom, h: r.h * this.zoom }
  }

  panBy(dxScreen: number, dyScreen: number): void {
    this.x -= dxScreen / this.zoom
    this.y -= dyScreen / this.zoom
  }

  /** Zooms keeping the board point under `screen` where it is. */
  zoomAt(zoom: number, screen: Point): void {
    const before = this.toBoard(screen)
    this.zoom = clamp(zoom, MIN_ZOOM, MAX_ZOOM)
    this.x = before.x - screen.x / this.zoom
    this.y = before.y - screen.y / this.zoom
  }

  /** Shows the rectangle whole, centered, with a margin; at most 100%. */
  fit(r: Rect, width: number, height: number, margin = 48): void {
    const zoom = clamp(Math.min((width - margin * 2) / r.w, (height - margin * 2) / r.h, 1), MIN_ZOOM, MAX_ZOOM)
    this.zoom = zoom
    this.x = r.x + r.w / 2 - width / 2 / zoom
    this.y = r.y + r.h / 2 - height / 2 / zoom
  }

  /** The board area on screen. */
  visible(width: number, height: number): Rect {
    return { x: this.x, y: this.y, w: width / this.zoom, h: height / this.zoom }
  }
}
