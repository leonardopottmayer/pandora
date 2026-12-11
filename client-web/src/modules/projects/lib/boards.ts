import type { TFunction } from 'i18next'
import type { BacklogLevelDto, BoardCardDto, BoardColumnDto, BoardLaneDto, BoardSummaryDto, ItemTypeDto } from '../models'
import { allowedStates, reasonsFor } from './process'

const byPosition = <T extends { position: number }>(list: T[]) => [...list].sort((a, b) => a.position - b.position)

/** The leaf columns, depth-first in tree order: the board's columns from left to right. */
export function leafColumns(columns: BoardColumnDto[]): BoardColumnDto[] {
  return byPosition(columns).flatMap((c) => (c.children.length ? leafColumns(c.children) : [c]))
}

/** A header cell placed on a CSS grid (1-based lines): groups span their leaves, leaves reach the bottom row. */
export interface HeaderCell {
  column: BoardColumnDto
  row: number
  col: number
  colSpan: number
  rowSpan: number
}

/** The column tree as header rows, for any depth. */
export function headerRows(columns: BoardColumnDto[]): HeaderCell[][] {
  const depthOf = (list: BoardColumnDto[]): number => Math.max(0, ...list.map((c) => 1 + depthOf(c.children)))
  const depth = depthOf(columns)
  const rows: HeaderCell[][] = Array.from({ length: depth }, () => [])
  let col = 1
  const walk = (list: BoardColumnDto[], level: number) => {
    for (const column of byPosition(list)) {
      const start = col
      if (column.children.length) walk(column.children, level + 1)
      else col++
      rows[level].push({
        column,
        row: level + 1,
        col: start,
        colSpan: col - start,
        rowSpan: column.children.length ? 1 : depth - level,
      })
    }
  }
  walk(columns, 0)
  return rows
}

/** The column's WIP badge: cards in its subtree against its limit; WIP limits are shown, not enforced. */
export function wip(column: BoardColumnDto): { count: number; limit: number | null; over: boolean } {
  return { count: column.cardCount, limit: column.wipLimit, over: column.wipLimit != null && column.cardCount > column.wipLimit }
}

export const cellKey = (columnId: string, laneId: string) => `${columnId}:${laneId}`

/** The cards of each cell (leaf × lane), in the order the board sent them. */
export function groupCards(cards: BoardCardDto[]): Map<string, BoardCardDto[]> {
  const cells = new Map<string, BoardCardDto[]>()
  for (const card of cards) {
    const key = cellKey(card.columnId, card.laneId)
    cells.set(key, [...(cells.get(key) ?? []), card])
  }
  return cells
}

export type DropResolution =
  | { kind: 'same' }
  | { kind: 'not-mapped' }
  | { kind: 'not-allowed' }
  /** `reasons` not empty: the transition offers reasons, so the user picks one (optional) first. */
  | { kind: 'move'; stateId: string; reasons: string[] }

/**
 * What dropping `card` on `leaf` in `laneId` does: nothing, a refusal, or a move into the state the leaf maps for
 * the card's type. The backend stays the authority; this decides what to ask and what to offer.
 */
export function resolveDrop(card: BoardCardDto, leaf: BoardColumnDto, laneId: string, type: ItemTypeDto | undefined): DropResolution {
  if (card.columnId === leaf.id && card.laneId === laneId) return { kind: 'same' }
  const stateId = leaf.mappings.find((m) => m.itemTypeId === card.itemTypeId)?.stateId
  if (!type || !stateId) return { kind: 'not-mapped' }
  if (!allowedStates(type, card.stateId).some((s) => s.id === stateId)) return { kind: 'not-allowed' }
  return { kind: 'move', stateId, reasons: reasonsFor(type, card.stateId, stateId) }
}

/** The lane's name; the backend names the default lane "Default", which the UI translates. */
export function laneName(lane: BoardLaneDto, t: TFunction): string {
  return lane.isDefault && lane.name === 'Default' ? t('projects.boards.defaultLane') : lane.name
}

/** Each leaf's name with its groups ("Rollout › Production release"), for menus. */
export function leafPaths(columns: BoardColumnDto[], prefix = ''): Map<string, string> {
  const paths = new Map<string, string>()
  for (const c of byPosition(columns)) {
    const path = prefix ? `${prefix} › ${c.name}` : c.name
    if (c.children.length) for (const [id, p] of leafPaths(c.children, path)) paths.set(id, p)
    else paths.set(c.id, path)
  }
  return paths
}

/** A node of an ordered tree (board columns, iterations). */
export interface TreeNode<T> {
  id: string
  position: number
  children: T[]
}

/** A column (or any tree node) in a settings list: its depth and where it sits among its siblings. */
export interface FlatColumn<T extends TreeNode<T> = BoardColumnDto> {
  column: T
  depth: number
  parent: T | null
  siblings: T[]
  index: number
}

/** The column tree as an indented list, depth-first. */
export function flattenColumns<T extends TreeNode<T> = BoardColumnDto>(columns: T[], parent: T | null = null, depth = 0): FlatColumn<T>[] {
  const siblings = byPosition(columns)
  return siblings.flatMap((column, index) => [
    { column, depth, parent, siblings, index },
    ...flattenColumns(column.children, column, depth + 1),
  ])
}

export type ColumnTarget = { parentId: string | null; position: number }

/** The moves a column can make in the settings list; null when it can't. */
export function columnMoves<T extends TreeNode<T>>(flat: FlatColumn<T>[], entry: FlatColumn<T>) {
  const { parent, siblings, index } = entry
  const parentId = parent?.id ?? null
  const previous = siblings[index - 1]
  const parentEntry = parent ? flat.find((f) => f.column.id === parent.id) : undefined
  return {
    up: index > 0 ? { parentId, position: index - 1 } : null,
    down: index < siblings.length - 1 ? { parentId, position: index + 1 } : null,
    // Under the previous sibling, last among its children.
    indent: previous ? { parentId: previous.id, position: previous.children.length } : null,
    // Beside its parent, right after it.
    outdent: parentEntry ? { parentId: parentEntry.parent?.id ?? null, position: parentEntry.index + 1 } : null,
  } satisfies Record<string, ColumnTarget | null>
}

/** Boards for the picker: grouped by level in level order, the default board first in each. */
export function boardGroups(boards: BoardSummaryDto[], levels: BacklogLevelDto[]) {
  return byPosition(levels)
    .map((level) => ({
      level,
      boards: byPosition(boards.filter((b) => b.backlogLevelId === level.id)).sort((a, b) => Number(b.isDefault) - Number(a.isDefault)),
    }))
    .filter((g) => g.boards.length > 0)
}

/** The board `projects/:key/boards` opens: the requirement level's default board, else the first one. */
export function landingBoard(boards: BoardSummaryDto[], levels: BacklogLevelDto[]): BoardSummaryDto | undefined {
  const requirement = levels.find((l) => l.kind === 'requirement')
  return boards.find((b) => b.isDefault && b.backlogLevelId === requirement?.id) ?? boardGroups(boards, levels)[0]?.boards[0] ?? boards[0]
}
