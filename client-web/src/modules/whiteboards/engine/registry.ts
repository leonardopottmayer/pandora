import type { Point, Rect } from './geometry'
import type { EngineHost } from './host'
import type { BoardItem, ItemData } from './model'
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

/** One item type. The engine only goes through these; it never names a type. */
export interface ItemTypeDefinition {
  type: string
  defaultSize: { w: number; h: number }
  /** The type's own fields for a new item, its `data`. */
  create(): ItemData
  draw(item: BoardItem, env: DrawEnv): void
  /** Whether a point in the item's frame touches it. */
  hitTest(item: BoardItem, local: Point, tolerance: number): boolean
  /** Where its text goes, in the item's frame; null when it holds none. */
  textBox(item: BoardItem): Rect | null
  /** Its height follows its text (free text): the engine sets it after edits and resizes. */
  autoHeight?: boolean
}

const itemTypes = new Map<string, ItemTypeDefinition>()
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
