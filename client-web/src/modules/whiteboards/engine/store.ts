import { bounds, intersects, type Rect } from './geometry'
import type { BoardItem } from './model'
import { itemType } from './registry'
import { GridIndex } from './spatial'

export const byZ = (a: BoardItem, b: BoardItem): number => a.z - b.z

/**
 * The items of the open board, their boxes in the spatial index, and their drawing order. Items without a box of their
 * own (connectors) are placed here, and placed again whenever an item they attach to changes.
 */
export class ItemStore {
  private items = new Map<string, BoardItem>()
  private boxes = new Map<string, Rect>()
  private index = new GridIndex()
  private ordered: BoardItem[] | null = null
  /** The items placed from others. */
  private placed = new Set<string>()
  private readonly find = (id: string) => this.items.get(id)

  constructor(items: BoardItem[] = []) {
    items.forEach((item) => this.set(item))
  }

  get size(): number {
    return this.items.size
  }

  get(id: string): BoardItem | undefined {
    return this.items.get(id)
  }

  has(id: string): boolean {
    return this.items.has(id)
  }

  box(id: string): Rect | undefined {
    return this.boxes.get(id)
  }

  set(item: BoardItem): void {
    const type = itemType(item.type)
    if (type.place) this.placed.add(item.id)
    this.put(type.place ? type.place(item, this.find) : item)
    if (!type.place) this.replaceAttached(item.id)
  }

  remove(id: string): void {
    this.items.delete(id)
    this.boxes.delete(id)
    this.index.remove(id)
    this.placed.delete(id)
    this.ordered = null
    this.replaceAttached(id)
  }

  /** The items attached to any of these (the connectors that go with them). */
  attachedTo(ids: Set<string>): BoardItem[] {
    return [...this.placed]
      .map(this.find)
      .filter((item): item is BoardItem => !!item && !!itemType(item.type).attachedTo?.(item).some((id) => ids.has(id)))
  }

  private put(item: BoardItem) {
    const box = bounds(item)
    this.items.set(item.id, item)
    this.boxes.set(item.id, box)
    this.index.set(item.id, box)
    this.ordered = null
  }

  // ponytail: scans every connector on each change; keep an id → connectors index if big boards get slow.
  private replaceAttached(id: string) {
    for (const item of this.attachedTo(new Set([id]))) this.put(itemType(item.type).place!(item, this.find))
  }

  /** Every item, bottom to top. */
  all(): BoardItem[] {
    this.ordered ??= [...this.items.values()].sort(byZ)
    return this.ordered
  }

  /** The items whose box touches the rectangle, bottom to top. */
  inRect(r: Rect): BoardItem[] {
    const found: BoardItem[] = []
    for (const id of this.index.query(r)) if (intersects(this.boxes.get(id)!, r)) found.push(this.items.get(id)!)
    return found.sort(byZ)
  }

  topZ(): number {
    const all = this.all()
    return all.length ? all[all.length - 1].z : 0
  }
}
