import { union, type Rect } from '../geometry'
import type { EngineHost } from '../host'
import type { Bitmap } from '../images'
import type { BoardItem } from '../model'
import type { DrawEnv } from '../registry'
import { drawItem } from '../renderer'
import type { Measure, TextLayoutCache } from '../textLayout'
import { loadIconSet, setOf } from '../icons'
import { branchesBefore, treeParentOf } from '../tree'
import { writePdf, type PdfPage } from './pdf'
import { SvgContext } from './svgContext'

/** Board units around what is exported. */
export const EXPORT_MARGIN = 40
/** The longest side of an exported PNG, in pixels. */
export const MAX_PNG_SIDE = 8192
/** The longest side of a PDF page's picture, in pixels. */
const PDF_SIDE = 2400

/** What an export draws: the items, bottom to top, the board area around them, and how to draw them. */
export interface ExportSource {
  items: BoardItem[]
  region: Rect
  /** The light theme's colors, whoever exports (spec Q6). */
  host: EngineHost
  layout: TextLayoutCache
  measure: Measure
  /** Connectors jump over the ones below them (W2 D4). */
  lineJumps?: boolean
}

/** The area around some boxes, with the margin; null when there are none. */
export function exportRegion(boxes: Rect[]): Rect | null {
  const all = union(boxes)
  return all && { x: all.x - EXPORT_MARGIN, y: all.y - EXPORT_MARGIN, w: all.w + EXPORT_MARGIN * 2, h: all.h + EXPORT_MARGIN * 2 }
}

/** The scale a PNG is drawn at: the one asked, lowered so its longer side fits `max` pixels. */
export const pngScale = (region: Rect, scale: number, max = MAX_PNG_SIDE): number => Math.min(scale, max / Math.max(region.w, region.h))

/** Draws the source into a new canvas at `scale` pixels a unit, over the board color unless transparent. */
export async function renderCanvas(source: ExportSource, scale: number, transparent = false, size: 'original' | 'preview' = 'original'): Promise<HTMLCanvasElement> {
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
  const env = envFor(ctx, source, await loadImages(source, size))
  source.items.forEach((item) => drawItem(item, env))
  return canvas
}

export async function renderPng(source: ExportSource, scale: number, transparent: boolean): Promise<Blob> {
  return toBlob(await renderCanvas(source, scale, transparent), 'image/png')
}

/** The source as an SVG document: each item's drawing written as SVG elements, images embedded. */
export async function renderSvg(source: ExportSource): Promise<string> {
  const { region } = source
  const urls = new WeakMap<object, string>()
  const svg = new SvgContext((image) => {
    let url = urls.get(image)
    if (!url) {
      const bitmap = image as unknown as Bitmap
      const canvas = document.createElement('canvas')
      canvas.width = bitmap.width
      canvas.height = bitmap.height
      canvas.getContext('2d')!.drawImage(image, 0, 0)
      urls.set(image, (url = canvas.toDataURL('image/png')))
    }
    return url
  })
  svg.fillStyle = source.host.color('canvas')
  svg.fillRect(0, 0, region.w, region.h)
  svg.setTransform(1, 0, 0, 1, -region.x, -region.y)
  const env = envFor(svg as unknown as CanvasRenderingContext2D, source, await loadImages(source, 'original'))
  source.items.forEach((item) => drawItem(item, env))
  return svg.toSvg(region.w, region.h)
}

/** A PDF of one page per source (a frame each, or the board or selection), each page a JPEG of it. */
export async function renderPdf(sources: ExportSource[]): Promise<Blob> {
  const pages: PdfPage[] = []
  for (const source of sources) {
    const canvas = await renderCanvas(source, pngScale(source.region, 2, PDF_SIDE))
    const jpeg = new Uint8Array(await (await toBlob(canvas, 'image/jpeg', 0.9)).arrayBuffer())
    // A board unit is a CSS pixel, 0.75 point; PDF pages stop at 14,400 points a side.
    const points = Math.min(0.75, 14400 / Math.max(source.region.w, source.region.h))
    pages.push({ jpeg, width: canvas.width, height: canvas.height, pageWidth: source.region.w * points, pageHeight: source.region.h * points })
  }
  return new Blob([writePdf(pages) as BlobPart], { type: 'application/pdf' })
}

function envFor(ctx: CanvasRenderingContext2D, source: ExportSource, images: Map<string, Bitmap>): DrawEnv {
  // Branch lines between the exported tree nodes (W3); a node whose parent is left out draws none.
  const byId = new Map(source.items.map((item) => [item.id, item]))
  return {
    branches: (item) => (byId.has(treeParentOf(item) ?? '') ? branchesBefore(item, () => true, (id) => byId.get(id), () => []) : []),
    ctx, host: source.host, zoom: 1, dpr: 1, lod: false, layout: source.layout, measure: source.measure,
    images: { get: (id: string) => images.get(id) ?? 'broken' },
    under: source.lineJumps ? (item) => source.items.filter((other) => other.type === item.type && other.z < item.z) : undefined,
  }
}

/** Every image the items show, at full size, decoded before drawing (a missing one draws as missing). */
async function loadImages(source: ExportSource, size: 'original' | 'preview'): Promise<Map<string, Bitmap>> {
  // The icon sets the items use, so their icons draw instead of waiting (W4).
  const sets = new Set(source.items.map((item) => setOf(item.icon)).filter((set) => set !== null))
  await Promise.allSettled([...sets].map(loadIconSet))
  const ids = [...new Set(source.items.map((item) => item.image).filter((id): id is string => typeof id === 'string' && !!id))]
  const loaded = await Promise.allSettled(ids.map((id) => source.host.image(id, size)))
  const images = new Map<string, Bitmap>()
  loaded.forEach((r, i) => r.status === 'fulfilled' && images.set(ids[i], r.value))
  return images
}

const toBlob = (canvas: HTMLCanvasElement, type: string, quality?: number): Promise<Blob> =>
  new Promise((resolve, reject) => canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new Error('Export failed'))), type, quality))
