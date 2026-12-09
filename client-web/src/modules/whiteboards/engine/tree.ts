import type { Point } from './geometry'
import type { BoardItem } from './model'
import { patchOf, type ItemPatch } from './commands'
import { sidePort, type Port } from './items/connector/routing'
import { itemType, type Side } from './registry'

/**
 * Trees (W3): mind maps, org charts, work breakdowns. A node names its parent node in `treeParent` (D1); the root keeps
 * the layout in `treeLayout`; `collapsed` hides a node's descendants. The layout places every node from the root's
 * position (D2); siblings keep the order they have on the cross axis (D3). The backend's `BoardTrees` lays out the same.
 */
export type TreeLayout = 'right' | 'both' | 'down'

export const TREE_LAYOUTS: TreeLayout[] = ['right', 'both', 'down']

/** Board units between a node and its children: across (`right`, `both`) and down. */
export const LEVEL_ACROSS = 80
export const LEVEL_DOWN = 60
/** Board units between siblings. */
export const SIBLING_GAP = 20

/** The colors a mind map's branches take in turn (D4): the palette without its neutrals. */
export const BRANCH_COLORS = ['blue', 'green', 'orange', 'purple', 'red', 'cyan', 'pink', 'lime', 'yellow']

/** The item types that can be nodes. */
const NODE_TYPES = new Set(['sticky', 'shape', 'text'])
export const canBeNode = (item: BoardItem): boolean => NODE_TYPES.has(item.type)

export const treeParentOf = (item: BoardItem): string | undefined =>
  typeof item.treeParent === 'string' && item.treeParent ? item.treeParent : undefined

export const layoutOf = (root: BoardItem): TreeLayout =>
  TREE_LAYOUTS.includes(root.treeLayout as TreeLayout) ? (root.treeLayout as TreeLayout) : 'right'

/** The board positions of the root's visible descendants (not the root's own: it stays where it is). */
export function layoutTree(root: BoardItem, childrenOf: (id: string) => BoardItem[]): Map<string, Point> {
  const layout = layoutOf(root)
  const down = layout === 'down'
  const cross = (i: BoardItem) => (down ? i.w : i.h)
  const main = (i: BoardItem) => (down ? i.h : i.w)
  const crossCenter = (i: BoardItem) => (down ? i.x + i.w / 2 : i.y + i.h / 2)
  const level = down ? LEVEL_DOWN : LEVEL_ACROSS
  const open = (i: BoardItem) =>
    i.collapsed === true ? [] : [...childrenOf(i.id)].sort((a, b) => crossCenter(a) - crossCenter(b) || a.z - b.z)

  const extents = new Map<string, number>()
  const extent = (i: BoardItem): number => {
    let e = extents.get(i.id)
    if (e === undefined) {
      const kids = open(i)
      const sum = kids.reduce((s, k) => s + extent(k), 0) + SIBLING_GAP * (kids.length - 1)
      extents.set(i.id, (e = Math.max(cross(i), kids.length ? sum : 0)))
    }
    return e
  }

  const out = new Map<string, Point>()
  // Children stacked on the cross axis, centred on their parent, one level out on the side `dir` points to.
  const placeKids = (parentMain: number, parentMainSize: number, center: number, kids: BoardItem[], dir: 1 | -1) => {
    const total = kids.reduce((s, k) => s + extent(k), 0) + SIBLING_GAP * (kids.length - 1)
    let at = center - total / 2
    for (const kid of kids) {
      const e = extent(kid)
      const kidMain = dir > 0 ? parentMain + parentMainSize + level : parentMain - level - main(kid)
      const kidCenter = at + e / 2
      out.set(kid.id, down ? { x: kidCenter - kid.w / 2, y: kidMain } : { x: kidMain, y: kidCenter - kid.h / 2 })
      placeKids(kidMain, main(kid), kidCenter, open(kid), dir)
      at += e + SIBLING_GAP
    }
  }

  const kids = open(root)
  const rootMain = down ? root.y : root.x
  if (layout === 'both') {
    const middle = root.x + root.w / 2
    placeKids(rootMain, root.w, crossCenter(root), kids.filter((k) => k.x + k.w / 2 >= middle), 1)
    placeKids(rootMain, root.w, crossCenter(root), kids.filter((k) => k.x + k.w / 2 < middle), -1)
  } else placeKids(rootMain, main(root), crossCenter(root), kids, 1)
  return out
}

/**
 * A root just set to `both`: every other child, in order, goes to the left, so the layout splits them. The backend's
 * `BoardTrees.Balance` does the same.
 */
export function balanceBoth(root: BoardItem, kids: BoardItem[]): ItemPatch[] {
  const middle = root.x + root.w / 2
  const ordered = [...kids].sort((a, b) => a.y + a.h / 2 - (b.y + b.h / 2) || a.x + a.w / 2 - (b.x + b.w / 2))
  return ordered.flatMap((kid, i) => {
    const center = kid.x + kid.w / 2
    return (i % 2 === 1) === center < middle ? [] : [patchOf(kid, { x: 2 * middle - center - kid.w / 2 })]
  })
}

/** The root of a node's tree: the topmost node above it on the board. */
export function rootOf(item: BoardItem, get: (id: string) => BoardItem | undefined): BoardItem {
  let at = item
  for (let up = get(treeParentOf(at) ?? ''), guard = 0; up && guard < 10_000; up = get(treeParentOf(at) ?? ''), guard++) at = up
  return at
}

/**
 * The line from a node to one of its children, as a connector that is never on the board: curved out of the side
 * facing the child (`right`, `both`), elbow down (`down`); in the child's stroke, gray when it has none.
 */
export function branchLine(parent: BoardItem, child: BoardItem, layout: TreeLayout): BoardItem {
  const left = layout === 'both' && child.x + child.w / 2 < parent.x + parent.w / 2
  const [from, to]: Side[] = layout === 'down' ? ['bottom', 'top'] : left ? ['left', 'right'] : ['right', 'left']
  const style = child.style as { stroke?: unknown } | undefined
  const connector = itemType('connector')
  return connector.place!(
    {
      id: `branch:${child.id}`, type: 'connector', x: 0, y: 0, w: 1, h: 1, rotation: 0, z: child.z,
      from: { item: parent.id, anchor: from }, to: { item: child.id, anchor: to },
      routing: layout === 'down' ? 'elbow' : 'curved',
      style: { stroke: typeof style?.stroke === 'string' ? style.stroke : 'gray', strokeWidth: 'm', dash: 'solid', startArrow: 'none', endArrow: 'none' },
    },
    (id) => (id === parent.id ? parent : id === child.id ? child : undefined),
  )
}

/**
 * The branch lines to draw just before an item: the one from its parent, and those to its children that are not
 * drawn themselves (`drawn`), so a line between a node in view and one out of it still shows.
 */
export function branchesBefore(
  item: BoardItem,
  drawn: (id: string) => boolean,
  get: (id: string) => BoardItem | undefined,
  childrenOf: (id: string) => BoardItem[],
): BoardItem[] {
  const lines: BoardItem[] = []
  const parent = get(treeParentOf(item) ?? '')
  if (parent) lines.push(branchLine(parent, item, layoutOf(rootOf(parent, get))))
  if (item.collapsed !== true) {
    const kids = childrenOf(item.id).filter((kid) => !drawn(kid.id))
    if (kids.length) {
      const layout = layoutOf(rootOf(item, get))
      for (const kid of kids) lines.push(branchLine(item, kid, layout))
    }
  }
  return lines
}

/** Moves for every node whose place the layout changed, across all the trees on the board (W3 D2). */
export function treeMoves(store: { treeRoots(): BoardItem[]; childrenOf(id: string): BoardItem[]; get(id: string): BoardItem | undefined }): ItemPatch[] {
  const patches: ItemPatch[] = []
  for (const root of store.treeRoots()) {
    for (const [id, at] of layoutTree(root, (parent) => store.childrenOf(parent))) {
      const node = store.get(id)!
      if (Math.abs(node.x - at.x) > 0.001 || Math.abs(node.y - at.y) > 0.001) patches.push(patchOf(node, { x: at.x, y: at.y }))
    }
  }
  return patches
}

/** Where a node's collapse circle goes (W3): its side facing away from the root, before the offset outward. */
export function foldSpot(item: BoardItem, root: BoardItem): Port {
  const layout = layoutOf(root)
  const left = layout === 'both' && item.id !== root.id && item.x + item.w / 2 < root.x + root.w / 2
  return sidePort(item, layout === 'down' ? 'bottom' : left ? 'left' : 'right')
}

/**
 * Where a new node of `parent` goes before the layout runs (W3 D3): just past `after`, else past its last child (in
 * `both`, a child of the root on the side with fewer), so the layout keeps it there. The backend's `BoardTrees.Prepare`
 * does the same.
 */
export function newNodePlace(parent: BoardItem, after: BoardItem | null, kids: BoardItem[], root: BoardItem, size: { w: number; h: number }): Point {
  const layout = layoutOf(root)
  const down = layout === 'down'
  const both = layout === 'both'
  const isRoot = !treeParentOf(parent)
  const cx = (i: BoardItem) => i.x + i.w / 2
  const cross = (i: BoardItem) => (down ? cx(i) : i.y + i.h / 2)
  const onLeft = (i: BoardItem) => cx(i) < cx(root)
  const left = both && (after ? onLeft(after) : isRoot ? kids.filter((k) => !onLeft(k)).length > kids.filter(onLeft).length : onLeft(parent))
  const side = kids.filter((k) => !both || !isRoot || onLeft(k) === left)
  const last = after ? cross(after) : side.length ? Math.max(...side.map(cross)) : cross(parent)
  return {
    x: down ? last + 1 - size.w / 2 : left ? parent.x - size.w - 1 : parent.x + parent.w + 1,
    y: down ? parent.y + parent.h + 1 : last + 1 - size.h / 2,
  }
}
