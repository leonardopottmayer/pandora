import { union, type Rect } from '../geometry'
import type { EngineHost } from '../host'
import type { BoardItem } from '../model'
import type { DrawEnv, ImageSource } from '../registry'
import { canvasMeasure, drawItem } from '../renderer'
import { TextLayoutCache } from '../textLayout'
import { writePdf, type PdfPage } from './pdf'
import { SvgContext } from './svgContext'
import { foreignKeysOf } from '../items/dbtable'

/** Board units around what is exported. */
export const EXPORT_MARGIN = 40
/** The longest side of an exported PNG, in pixels. */
export const MAX_PNG_SIDE = 8192
/** The longest side of a PDF page's picture, in pixels. */
const PDF_SIDE = 2400

/** What an export draws: the items, bottom to top, the board area around them, and the colors (the light theme). */
export interface ExportSource {
  items: BoardItem[]
  region: Rect
  host: EngineHost
  /** The images already decoded on the board; one not loaded yet draws as a grey box. */
  images?: ImageSource
}

/** The area around some boxes, with the margin; null when there are none. */
export function exportRegion(boxes: Rect[]): Rect | null {
  const all = union(boxes)
  return all && { x: all.x - EXPORT_MARGIN, y: all.y - EXPORT_MARGIN, w: all.w + EXPORT_MARGIN * 2, h: all.h + EXPORT_MARGIN * 2 }
}

/** The scale a PNG is drawn at: the one asked, lowered so its longer side fits `max` pixels. */
export const pngScale = (region: Rect, scale: number, max = MAX_PNG_SIDE): number => Math.min(scale, max / Math.max(region.w, region.h))

/** Draws the source into a new canvas at `scale` pixels a unit, over the board color unless transparent. */
export function renderCanvas(source: ExportSource, scale: number, transparent = false): HTMLCanvasElement {
  const { region } = source
  const s = pngScale(region, scale)
  const canvas = document.createElement('canvas')
  canvas.width = Math.max(1, Math.ceil(region.w * s))
  canvas.height = Math.max(1, Math.ceil(region.h * s))
  const ctx = canvas.getContext('2d')!
  if (!transparent) {
    ctx.fillStyle = source.host.color('canvas')
    ctx.fillRect(0, 0, canvas.width, canvas.height)
  }
  ctx.setTransform(s, 0, 0, s, -region.x * s, -region.y * s)
  const env = envFor(ctx, source)
  source.items.forEach((item) => drawItem(item, env))
  return canvas
}

export const renderPng = (source: ExportSource, scale: number, transparent: boolean): Promise<Blob> =>
  toBlob(renderCanvas(source, scale, transparent), 'image/png')

/** The source as an SVG document: each item's drawing written as SVG elements. */
export function renderSvg(source: ExportSource): string {
  const { region } = source
  // Pictures already in the page as `data:` URLs (the cloud icons) go in as they are; others are left out.
  const svg = new SvgContext((image) => (image instanceof HTMLImageElement && image.src.startsWith('data:') ? image.src : ''))
  svg.fillStyle = source.host.color('canvas')
  svg.fillRect(0, 0, region.w, region.h)
  svg.setTransform(1, 0, 0, 1, -region.x, -region.y)
  const env = envFor(svg as unknown as CanvasRenderingContext2D, source)
  source.items.forEach((item) => drawItem(item, env))
  return svg.toSvg(region.w, region.h)
}

/** A PDF of one page per source (a frame each, or the board or selection), each page a JPEG of it. */
export async function renderPdf(sources: ExportSource[]): Promise<Blob> {
  const pages: PdfPage[] = []
  for (const source of sources) {
    const canvas = renderCanvas(source, pngScale(source.region, 2, PDF_SIDE))
    const jpeg = new Uint8Array(await (await toBlob(canvas, 'image/jpeg', 0.9)).arrayBuffer())
    // A board unit is a CSS pixel, 0.75 point; PDF pages stop at 14,400 points a side.
    const points = Math.min(0.75, 14400 / Math.max(source.region.w, source.region.h))
    pages.push({ jpeg, width: canvas.width, height: canvas.height, pageWidth: source.region.w * points, pageHeight: source.region.h * points })
  }
  return new Blob([writePdf(pages) as BlobPart], { type: 'application/pdf' })
}

const envFor = (ctx: CanvasRenderingContext2D, source: ExportSource): DrawEnv => ({
  ctx, host: source.host, zoom: 1, lod: false, layout: new TextLayoutCache(), measure: canvasMeasure(), images: source.images,
  foreignKeys: foreignKeysOf(source.items),
})

const toBlob = (canvas: HTMLCanvasElement, type: string, quality?: number): Promise<Blob> =>
  new Promise((resolve, reject) => canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new Error('Export failed'))), type, quality))
