import type { Rect } from './geometry'

const CELL = 512

/**
 * Item boxes bucketed in a uniform grid, to find what is in view or under the mouse without walking every item.
 * ponytail: uniform grid; an R-tree if very uneven boards (a few huge items) measure slow.
 */
export class GridIndex {
  private cells = new Map<string, Set<string>>()
  private keysOf = new Map<string, string[]>()

  set(id: string, r: Rect): void {
    this.remove(id)
    const keys: string[] = []
    const x1 = Math.floor(r.x / CELL)
    const y1 = Math.floor(r.y / CELL)
    const x2 = Math.floor((r.x + r.w) / CELL)
    const y2 = Math.floor((r.y + r.h) / CELL)
    for (let cx = x1; cx <= x2; cx++) {
      for (let cy = y1; cy <= y2; cy++) {
        const key = `${cx},${cy}`
        let cell = this.cells.get(key)
        if (!cell) this.cells.set(key, (cell = new Set()))
        cell.add(id)
        keys.push(key)
      }
    }
    this.keysOf.set(id, keys)
  }

  remove(id: string): void {
    for (const key of this.keysOf.get(id) ?? []) {
      const cell = this.cells.get(key)
      cell?.delete(id)
      if (cell?.size === 0) this.cells.delete(key)
    }
    this.keysOf.delete(id)
  }

  /** Ids whose cells touch the rectangle: candidates, to be checked against their real boxes. */
  query(r: Rect): Set<string> {
    const found = new Set<string>()
    const x1 = Math.floor(r.x / CELL)
    const y1 = Math.floor(r.y / CELL)
    const x2 = Math.floor((r.x + r.w) / CELL)
    const y2 = Math.floor((r.y + r.h) / CELL)
    // A huge rectangle (zoomed far out) would walk millions of empty cells: walk the filled ones instead.
    if ((x2 - x1 + 1) * (y2 - y1 + 1) > this.cells.size) {
      for (const [key, ids] of this.cells) {
        const [cx, cy] = key.split(',').map(Number)
        if (cx >= x1 && cx <= x2 && cy >= y1 && cy <= y2) ids.forEach((id) => found.add(id))
      }
      return found
    }
    for (let cx = x1; cx <= x2; cx++) {
      for (let cy = y1; cy <= y2; cy++) this.cells.get(`${cx},${cy}`)?.forEach((id) => found.add(id))
    }
    return found
  }
}
