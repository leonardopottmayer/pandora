import type { Point, Rect } from './geometry'
import type { EngineHost } from './host'
import type { BoardItem } from './model'
import type { Measure, TextLayoutCache } from './textLayout'

/** What a type's drawing gets: the context is already in the item's frame ((0, 0) its top-left corner). */
export interface DrawEnv {
  ctx: CanvasRenderingContext2D
  host: EngineHost
  zoom: number
  /** Zoomed far out: draw cheap (text as bars, no shadows). */
  lod: boolean
  layout: TextLayoutCache
  measure: Measure
}

export type StyleKey = 'fill' | 'stroke' | 'fontSize' | 'align'

/** One item type (spec §5). The core only goes through these; it never names a type. */
export interface ItemTypeDefinition {
  type: string
  defaultSize: { w: number; h: number }
  /** The type's own fields for a new item; the engine adds id, position, size, rotation and z. */
  create(options: { shape?: string }): Record<string, unknown>
  draw(item: BoardItem, env: DrawEnv): void
  /** Whether a point in the item's frame touches it. */
  hitTest(item: BoardItem, local: Point, tolerance: number): boolean
  /** Where its text goes, in the item's frame; null when it holds none. */
  textBox(item: BoardItem): Rect | null
  /** What the style panel offers for it. */
  styles: StyleKey[]
}

/** One shape of a library (spec §4): its outline, its inside and where its text goes, for any size. */
export interface ShapeDefinition {
  name: string
  library: string
  outline(path: CanvasPath, w: number, h: number): void
  contains(w: number, h: number, x: number, y: number): boolean
  textBox(w: number, h: number): Rect
}

const itemTypes = new Map<string, ItemTypeDefinition>()
const shapes = new Map<string, ShapeDefinition>()
let fallback: ItemTypeDefinition | null = null

export function registerItemType(definition: ItemTypeDefinition): void {
  itemTypes.set(definition.type, definition)
}

/** The definition that draws items of a type nobody registered (kept and saved untouched). */
export function registerFallbackType(definition: ItemTypeDefinition): void {
  fallback = definition
}

export function itemType(type: string): ItemTypeDefinition {
  const definition = itemTypes.get(type) ?? fallback
  if (!definition) throw new Error('No fallback item type registered')
  return definition
}

export const isKnownType = (type: string): boolean => itemTypes.has(type)

export function registerShape(definition: ShapeDefinition): void {
  shapes.set(definition.name, definition)
}

export const shapeOf = (name: unknown): ShapeDefinition | undefined =>
  typeof name === 'string' ? shapes.get(name) : undefined

export const shapesOf = (library: string): ShapeDefinition[] => [...shapes.values()].filter((s) => s.library === library)
