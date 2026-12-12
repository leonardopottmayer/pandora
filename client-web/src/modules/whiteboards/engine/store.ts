import { bounds, intersects, type Rect } from './geometry'
import type { BoardItem } from './model'
import { itemType, layerOf } from './registry'
import { GridIndex } from './spatial'

/** Drawing order: frames under the rest, then by z. */
export const byZ = (a: BoardItem, b: BoardItem): number => layerOf(a) - layerOf(b) || a.z - b.z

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
  /** Tree children by parent node, and the nodes under a collapsed one; built when asked, dropped on any change. */
  private kids: Map<string, BoardItem[]> | null = null
  private folded: Set<string> | null = null
  /** The board's hidden and locked layers, by id. */
  private hiddenLayers = new Set<string>()
  private lockedLayers = new Set<string>()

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
    this.kids = null
    this.folded = null
    const before = this.items.get(item.id)?.parent
    const type = itemType(item.type)
    if (type.place) this.placed.add(item.id)
    this.put(type.place ? type.place(item, this) : item)
    if (!type.place) this.replaceAttached(item.id)
    this.replaceUp(item.parent)
    if (before !== item.parent) this.replaceUp(before)
  }

  remove(id: string): void {
    this.kids = null
    this.folded = null
    const parent = this.items.get(id)?.parent
    this.items.delete(id)
    this.boxes.delete(id)
    this.index.remove(id)
    this.placed.delete(id)
    this.ordered = null
    this.replaceAttached(id)
    this.replaceUp(parent)
  }

  /** A node's children in its tree. */
  childrenOf(id: string): BoardItem[] {
    if (!this.kids) {
      this.kids = new Map()
      for (const item of this.items.values()) {
        const parent = item.tree?.parent
        if (parent && this.items.has(parent)) this.kids.set(parent, [...(this.kids.get(parent) ?? []), item])
      }
    }
    return this.kids.get(id) ?? []
  }

  /** The roots of the trees on the board: nodes with children and no parent node. */
  treeRoots(): BoardItem[] {
    this.childrenOf('')
    return [...this.kids!.keys()].map((id) => this.items.get(id)!).filter((item) => !item.tree?.parent || !this.items.has(item.tree.parent))
  }

  /** A node's whole branch (not itself). */
  branch(id: string): BoardItem[] {
    const found: BoardItem[] = []
    for (let next = this.childrenOf(id); next.length; next = next.flatMap((kid) => this.childrenOf(kid.id))) found.push(...next)
    return found
  }

  /** Takes the board's layers (`board.layers`): which are hidden and which locked. */
  setLayers(layers: unknown): void {
    const list = Array.isArray(layers) ? (layers as { id?: unknown; hidden?: unknown; locked?: unknown }[]) : []
    this.hiddenLayers = new Set(list.filter((l) => l.hidden === true).map((l) => String(l.id)))
    this.lockedLayers = new Set(list.filter((l) => l.locked === true).map((l) => String(l.id)))
    this.folded = null
  }

  /** Whether an item is off the board for now: under a collapsed node, or on a hidden layer. */
  isHidden(id: string): boolean {
    if (!this.folded) {
      this.folded = new Set()
      for (const item of this.items.values()) {
        if (item.tree?.collapsed) for (const hidden of this.branch(item.id)) this.folded.add(hidden.id)
        if (item.layer && this.hiddenLayers.has(item.layer)) this.folded.add(item.id)
      }
    }
    return this.folded.has(id)
  }

  /** Whether an item sits on a locked layer: drawn, but not picked. */
  isLayerLocked(item: BoardItem): boolean {
    return !!item.layer && this.lockedLayers.has(item.layer)
  }

  // ponytail: membersOf and descendants scan every item; keep a parent → members index if big boards get slow.
  /** The items that name this one as their parent. */
  membersOf(id: string): BoardItem[] {
    return this.all().filter((item) => item.parent === id)
  }

  /** What these items hold, at any depth (not themselves). */
  descendants(ids: string[]): BoardItem[] {
    const found: BoardItem[] = []
    const seen = new Set(ids)
    for (let i = 0, queue = [...ids]; i < queue.length; i++) {
      for (const member of this.membersOf(queue[i])) {
        if (seen.has(member.id)) continue
        seen.add(member.id)
        found.push(member)
        queue.push(member.id)
      }
    }
    return found
  }

  bottomZ(): number {
    const all = this.all()
    return all.length ? Math.min(...all.map((item) => item.z)) : 0
  }

  /** The items attached to any of these (the connectors that go with them). */
  attachedTo(ids: Set<string>): BoardItem[] {
    return [...this.placed]
      .map((id) => this.items.get(id))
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
    for (const item of this.attachedTo(new Set([id]))) this.put(itemType(item.type).place!(item, this))
  }

  /** Places again the placed parents up from `id` (a group's box is its members'). */
  private replaceUp(id: string | undefined) {
    for (let parent = id ? this.items.get(id) : undefined; parent; parent = parent.parent ? this.items.get(parent.parent) : undefined) {
      const place = itemType(parent.type).place
      if (!place) return
      this.put((parent = place(parent, this)))
    }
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
