import { bounds, intersects, union, type Rect } from './geometry'
import { BASE_LAYER, isLocked, type BoardItem } from './model'
import { itemType, parentOf } from './registry'
import { GridIndex } from './spatial'
import { treeParentOf } from './tree'

/**
 * The items of the open board, their boxes in the spatial index, and their drawing order. Items with no place of
 * their own are placed here: connectors from the items they hang on, groups from their members (spec Q4), and placed
 * again whenever those change. It also keeps who holds whom (an item's `parent`).
 */
export const layer = (item: BoardItem): number => itemType(item.type).layer ?? 2
/** Bottom to top: frames first, then swimlanes, then by z. */
export const byOrder = (a: BoardItem, b: BoardItem): number => layer(a) - layer(b) || a.z - b.z

export class ItemStore {
  private items = new Map<string, BoardItem>()
  /** Item id → the ids of the items hanging on it (kept even while the item is away, e.g. during an undo). */
  private hanging = new Map<string, Set<string>>()
  private hangsOn = new Map<string, string[]>()
  /** Frame or group id → the ids of its members on the board. */
  private members = new Map<string, Set<string>>()
  /** Tree node id → the ids of its child nodes (W3). */
  private treeKids = new Map<string, Set<string>>()
  /** The nodes under a collapsed node, and the connectors attached to them: off the board until opened (W3). */
  private folded: Set<string> | null = null
  /** The layers (W5 D3): every id the board knows, and the hidden and locked ones; an unknown layer is the base. */
  private layers = { known: new Set<string>(), hidden: new Set<string>(), locked: new Set<string>() }
  /** The items on a hidden layer, and the connectors attached to them: off the board until shown. */
  private layerHidden: Set<string> | null = null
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
    if (definition.container === 'group') item = this.groupBox(item)
    const before = this.items.get(item.id)
    this.join(item.id, before && parentOf(before), parentOf(item))
    relink(this.treeKids, item.id, before && treeParentOf(before), treeParentOf(item))
    if (!before || before.collapsed !== item.collapsed || (before && treeParentOf(before)) !== treeParentOf(item)) this.folded = null
    if (!before || before.layer !== item.layer) this.layerHidden = null
    this.put(item)
    this.replaceGroups(parentOf(item))
    if (before && parentOf(before) !== parentOf(item)) this.replaceGroups(parentOf(before))
    // Whatever hangs on it follows (connectors attach to items, never to other connectors).
    for (const id of this.hanging.get(item.id) ?? []) {
      const dependent = this.items.get(id)
      if (dependent) this.put(itemType(dependent.type).place!(dependent, (other) => this.items.get(other)))
    }
  }

  remove(id: string): void {
    const before = this.items.get(id)
    this.join(id, before && parentOf(before), undefined)
    relink(this.treeKids, id, before && treeParentOf(before), undefined)
    this.folded = null
    this.layerHidden = null
    this.items.delete(id)
    this.boxes.delete(id)
    this.index.remove(id)
    this.link(id, [])
    this.ordered = null
    if (before) this.replaceGroups(parentOf(before))
  }

  /** The direct members of a frame or group on the board. */
  membersOf(id: string): string[] {
    return [...(this.members.get(id) ?? [])].filter((member) => this.items.has(member))
  }

  /** Every item inside these, at any depth (not these themselves). */
  descendants(ids: Iterable<string>): string[] {
    const found = new Set<string>()
    const stack = [...ids]
    while (stack.length) {
      for (const member of this.membersOf(stack.pop()!)) {
        if (found.has(member)) continue
        found.add(member)
        stack.push(member)
      }
    }
    return [...found]
  }

  /** A tree node's child nodes on the board (W3). */
  childrenOf(id: string): BoardItem[] {
    return [...(this.treeKids.get(id) ?? [])].map((kid) => this.items.get(kid)).filter((kid): kid is BoardItem => !!kid)
  }

  /** Every node below these, at any depth (not these themselves). */
  subtree(ids: Iterable<string>): string[] {
    const found = new Set<string>()
    const stack = [...ids]
    while (stack.length) {
      for (const kid of this.childrenOf(stack.pop()!)) {
        if (found.has(kid.id)) continue
        found.add(kid.id)
        stack.push(kid.id)
      }
    }
    return [...found]
  }

  /** The roots of the trees on the board: nodes with children and no parent node on the board. */
  treeRoots(): BoardItem[] {
    const roots: BoardItem[] = []
    for (const [id, kids] of this.treeKids) {
      const root = this.items.get(id)
      if (!kids.size || !root) continue
      const up = treeParentOf(root)
      if (!up || !this.items.has(up)) roots.push(root)
    }
    return roots
  }

  /** Whether an item is hidden under a collapsed node (W3). */
  isFolded(id: string): boolean {
    if (!this.folded) {
      const under = this.subtree([...this.items.values()].filter((item) => item.collapsed === true).map((item) => item.id))
      this.folded = new Set([...under, ...this.hangingOn(under)])
    }
    return this.folded.has(id)
  }

  /** Sets the board's layers (W5 D3): the ids it knows, and which are hidden and locked. */
  setLayers(known: Iterable<string>, hidden: Iterable<string>, locked: Iterable<string>): void {
    this.layers = { known: new Set(known), hidden: new Set(hidden), locked: new Set(locked) }
    this.layerHidden = null
  }

  /** The layer an item is on: its `layer` when the board has it, else the base. */
  layerOf(item: BoardItem): string {
    return typeof item.layer === 'string' && this.layers.known.has(item.layer) ? item.layer : BASE_LAYER
  }

  /** Whether an item is off the board for now: under a collapsed node (W3) or on a hidden layer (W5). */
  isHidden(id: string): boolean {
    return this.isFolded(id) || this.onHiddenLayer(id)
  }

  /** Whether an item is on a hidden layer, or a connector attached to one that is. */
  onHiddenLayer(id: string): boolean {
    if (!this.layers.hidden.size) return false
    if (!this.layerHidden) {
      const on = [...this.items.values()].filter((item) => this.layers.hidden.has(this.layerOf(item))).map((item) => item.id)
      this.layerHidden = new Set([...on, ...this.hangingOn(on)])
    }
    return this.layerHidden.has(id)
  }

  /** Locked by itself (W1 D2) or by its layer (W5 D3): selected, never changed. */
  isLocked(item: BoardItem): boolean {
    return isLocked(item) || (this.layers.locked.size > 0 && this.layers.locked.has(this.layerOf(item)))
  }

  /** Every item not hidden, bottom to top. */
  visible(): BoardItem[] {
    return this.all().filter((item) => !this.isHidden(item.id))
  }

  /** The item a click on this one selects: its outermost group (frames do not take clicks for their contents). */
  outermost(item: BoardItem): BoardItem {
    let at = item
    for (let up = this.parentGroup(at); up; up = this.parentGroup(at)) at = up
    return at
  }

  private parentGroup(item: BoardItem): BoardItem | undefined {
    const parent = parentOf(item) && this.items.get(parentOf(item)!)
    return parent && itemType(parent.type).container === 'group' ? parent : undefined
  }

  private join(id: string, from: string | undefined, to: string | undefined) {
    if (from === to) return
    if (from) this.members.get(from)?.delete(id)
    if (!to) return
    let set = this.members.get(to)
    if (!set) this.members.set(to, (set = new Set()))
    set.add(id)
  }

  /** A group with the box around its members; where it was when it has none on the board (during an undo). */
  private groupBox(group: BoardItem): BoardItem {
    const box = union(this.membersOf(group.id).map((id) => this.boxes.get(id)!))
    return box ? { ...group, ...box, rotation: 0 } : group
  }

  /** Re-places the group an item is in, and the groups around it, after the item changed. */
  private replaceGroups(id: string | undefined) {
    for (let at = id && this.items.get(id); at && itemType(at.type).container === 'group'; at = parentOf(at) && this.items.get(parentOf(at)!)) {
      this.put(this.groupBox(at))
    }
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

  /** Every item, bottom to top (frames first, whatever their z). */
  all(): BoardItem[] {
    this.ordered ??= [...this.items.values()].sort(byOrder)
    return this.ordered
  }

  /** The items whose box touches the rectangle, bottom to top. */
  inRect(r: Rect): BoardItem[] {
    const found: BoardItem[] = []
    for (const id of this.index.query(r)) {
      if (intersects(this.boxes.get(id)!, r) && !this.isHidden(id)) found.push(this.items.get(id)!)
    }
    return found.sort(byOrder)
  }

  /**
   * The container an item dropped at the point lands in, leaving out some ids: the topmost swimlane there, else the
   * topmost frame (only frames when `framesOnly`: a swimlane's own landing).
   */
  frameAt(p: { x: number; y: number }, skip: Set<string>, framesOnly = false): BoardItem | null {
    const found = this.inRect({ x: p.x, y: p.y, w: 0, h: 0 }).filter((item) => !skip.has(item.id))
    const topmost = (container: string) => found.findLast((item) => itemType(item.type).container === container) ?? null
    return (!framesOnly && topmost('pool')) || topmost('frame')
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

/** Moves an id from one parent's set of children to another's. */
function relink(sets: Map<string, Set<string>>, id: string, from: string | undefined, to: string | undefined) {
  if (from === to) return
  if (from) sets.get(from)?.delete(id)
  if (!to) return
  let set = sets.get(to)
  if (!set) sets.set(to, (set = new Set()))
  set.add(id)
}
