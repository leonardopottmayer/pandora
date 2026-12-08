import { bounds, intersects, type Rect } from './geometry'
import type { BoardItem } from './model'
import { GridIndex } from './spatial'

/** The items of the open board, their boxes in the spatial index, and their drawing order. */
export class ItemStore {
  private items = new Map<string, BoardItem>()
  private boxes = new Map<string, Rect>()
  private index = new GridIndex()
  private ordered: BoardItem[] | null = null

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
    const box = bounds(item)
    this.items.set(item.id, item)
    this.boxes.set(item.id, box)
    this.index.set(item.id, box)
    this.ordered = null
  }

  remove(id: string): void {
    this.items.delete(id)
    this.boxes.delete(id)
    this.index.remove(id)
    this.ordered = null
  }

  /** Every item, bottom to top. */
  all(): BoardItem[] {
    this.ordered ??= [...this.items.values()].sort((a, b) => a.z - b.z)
    return this.ordered
  }

  /** The items whose box touches the rectangle, bottom to top. */
  inRect(r: Rect): BoardItem[] {
    const found: BoardItem[] = []
    for (const id of this.index.query(r)) {
      if (intersects(this.boxes.get(id)!, r)) found.push(this.items.get(id)!)
    }
    return found.sort((a, b) => a.z - b.z)
  }

  topZ(): number {
    const all = this.all()
    return all.length ? all[all.length - 1].z : 0
  }

  bottomZ(): number {
    const all = this.all()
    return all.length ? all[0].z : 0
  }
}
