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

/** What the tool placing an item was set to: the shape and its catalog size and colors. */
export interface ToolOptions {
  shape?: string
  size?: { w: number; h: number }
  style?: { fill?: string; stroke?: string }
}

/** One item type. The engine only goes through these; it never names a type. */
export interface ItemTypeDefinition {
  type: string
  defaultSize: { w: number; h: number }
  /** The type's own fields for a new item, its `data`; `options` are the tool's (the shape picked). */
  create(options: ToolOptions): ItemData
  draw(item: BoardItem, env: DrawEnv): void
  /** Whether a point in the item's frame touches it. */
  hitTest(item: BoardItem, local: Point, tolerance: number): boolean
  /** Where its text goes, in the item's frame; null when it holds none. */
  textBox(item: BoardItem): Rect | null
  /** Its height follows its text (free text): the engine sets it after edits and resizes. */
  autoHeight?: boolean
  /**
   * It has no box of its own (a connector): the document leaves out x, y, w, h and rotation, and the store asks
   * `place` for them from the items it attaches to, every time one of those changes.
   */
  place?(item: BoardItem, find: (id: string) => BoardItem | undefined): BoardItem
  /** The items it attaches to: it is placed again when they change, and goes when they go. */
  attachedTo?(item: BoardItem): string[]
  /** Its fields after a move by (dx, dy), when moving is more than changing x and y (a connector's free ends). */
  translate?(item: BoardItem, dx: number, dy: number): Partial<BoardItem>
  /** Its line, in board units, for a type drawn as one (a connector): the selection follows it and its ends get handles. */
  line?(item: BoardItem): Point[]
  /** Where its text is kept, when not in `data.text` (a connector's `label`). */
  textKey?: string
  /** The item as its text is laid out and edited: `data.text` and the text's style (a connector's label, small). */
  asText?(item: BoardItem): BoardItem
}

/** The item as its text is laid out: its type's view of it, or itself. */
export const textItem = (item: BoardItem): BoardItem => itemType(item.type).asText?.(item) ?? item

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

/** A side of an item a connector attaches to. */
export type Side = 'top' | 'right' | 'bottom' | 'left'

/** One shape of a pack: its outline, its inside and where its text goes, for any size. The pack's catalog gives its name, size and colors. */
export interface ShapeDefinition {
  /** `pack.key`, as the document names it (`basic.rectangle`). */
  name: string
  library: string
  outline(path: CanvasPath, w: number, h: number): void
  contains(w: number, h: number, x: number, y: number): boolean
  textBox(w: number, h: number): Rect
  /** Where connectors attach on each side; the middle of each side of the box when left out. */
  anchors?(w: number, h: number): Record<Side, Point>
  /** Its size and colors when the pack's catalog is not loaded (the icons in the bar); kept equal to the catalog. */
  defaultSize?: { w: number; h: number }
  style?: { fill?: string; stroke?: string }
  /** Its outline is only a line, never filled (an annotation's bracket, a stick figure). */
  open?: boolean
  /** Its outline is dashed unless the item picks a dash (a BPMN group). */
  dashed?: boolean
  /** Lines and marks inside it, after the outline, in the shape's stroke color; `family` is the board's font. */
  decorate?(ctx: CanvasRenderingContext2D, w: number, h: number, family: string, lines?: Record<string, number>): void
  /** The shape a new child of it takes in a tree; its own when left out. */
  child?: string
}

const shapes = new Map<string, ShapeDefinition>()

export function registerShape(definition: ShapeDefinition): void {
  shapes.set(definition.name, definition)
}

export const shapeOf = (name: unknown): ShapeDefinition | undefined => (typeof name === 'string' ? shapes.get(name) : undefined)
