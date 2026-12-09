import { bounds, intersects, type Rect } from './geometry'
import type { BoardItem } from './model'
import { itemType } from './registry'
import { GridIndex } from './spatial'

/**
 * The items of the open board, their boxes in the spatial index, and their drawing order. Items with no place of
 * their own (connectors) are placed here from the items they hang on, and placed again whenever those change.
 */
export class ItemStore {
  private items = new Map<string, BoardItem>()
  /** Item id → the ids of the items hanging on it (kept even while the item is away, e.g. during an undo). */
  private hanging = new Map<string, Set<string>>()
  private hangsOn = new Map<string, string[]>()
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
    const definition = itemType(item.type)
    if (definition.place) {
      this.link(item.id, definition.attachedTo?.(item) ?? [])
      item = definition.place(item, (id) => this.items.get(id))
    }
    this.put(item)
    // Whatever hangs on it follows (connectors attach to items, never to other connectors).
    for (const id of this.hanging.get(item.id) ?? []) {
      const dependent = this.items.get(id)
      if (dependent) this.put(itemType(dependent.type).place!(dependent, (other) => this.items.get(other)))
    }
  }

  remove(id: string): void {
    this.items.delete(id)
    this.boxes.delete(id)
    this.index.remove(id)
    this.link(id, [])
    this.ordered = null
  }

  /** The ids of the items on the board hanging on any of these (the connectors attached to them). */
  hangingOn(ids: Iterable<string>): string[] {
    const found = new Set<string>()
    for (const id of ids) for (const other of this.hanging.get(id) ?? []) if (this.items.has(other)) found.add(other)
    return [...found]
  }

  private put(item: BoardItem) {
    const box = bounds(item)
    this.items.set(item.id, item)
    this.boxes.set(item.id, box)
    this.index.set(item.id, box)
    this.ordered = null
  }

  private link(id: string, targets: string[]) {
    for (const target of this.hangsOn.get(id) ?? []) this.hanging.get(target)?.delete(id)
    if (targets.length) this.hangsOn.set(id, targets)
    else this.hangsOn.delete(id)
    for (const target of targets) {
      let set = this.hanging.get(target)
      if (!set) this.hanging.set(target, (set = new Set()))
      set.add(id)
    }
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
