import { describe, expect, it } from 'vitest'
import type { BacklogLevelDto, BoardCardDto, BoardColumnDto, BoardSummaryDto, ItemTypeDto } from '../models'
import {
  boardGroups,
  columnMoves,
  flattenColumns,
  groupCards,
  headerRows,
  landingBoard,
  leafColumns,
  leafPaths,
  resolveDrop,
  wip,
} from './boards'

let position = 0
const col = (id: string, children: BoardColumnDto[] = [], extra: Partial<BoardColumnDto> = {}): BoardColumnDto => ({
  id,
  parentId: null,
  name: id,
  color: null,
  wipLimit: null,
  definitionOfDone: null,
  position: position++,
  isLeaf: children.length === 0,
  mappings: [],
  cardCount: 0,
  children,
  ...extra,
})

// New | Rollout › (Production release | Post-release monitoring › (Day 1 | Week 1)) | Done
const tree = () => [
  col('new'),
  col('rollout', [col('release'), col('monitoring', [col('day1'), col('week1')])]),
  col('done'),
]

describe('leafColumns', () => {
  it('lists the leaves depth-first, by position', () => {
    expect(leafColumns(tree()).map((c) => c.id)).toEqual(['new', 'release', 'day1', 'week1', 'done'])
  })

  it('sorts siblings by position', () => {
    const columns = [col('b', [], { position: 2 }), col('a', [], { position: 1 })]
    expect(leafColumns(columns).map((c) => c.id)).toEqual(['a', 'b'])
  })
})

describe('headerRows', () => {
  it('spans groups over their leaves and stretches leaves to the last row', () => {
    const rows = headerRows(tree())
    const cell = (id: string) => rows.flat().find((c) => c.column.id === id)!

    expect(rows).toHaveLength(3)
    expect(rows.map((r) => r.map((c) => c.column.id))).toEqual([
      ['new', 'rollout', 'done'],
      ['release', 'monitoring'],
      ['day1', 'week1'],
    ])
    expect(cell('new')).toMatchObject({ row: 1, col: 1, colSpan: 1, rowSpan: 3 })
    expect(cell('rollout')).toMatchObject({ row: 1, col: 2, colSpan: 3, rowSpan: 1 })
    expect(cell('release')).toMatchObject({ row: 2, col: 2, colSpan: 1, rowSpan: 2 })
    expect(cell('monitoring')).toMatchObject({ row: 2, col: 3, colSpan: 2, rowSpan: 1 })
    expect(cell('week1')).toMatchObject({ row: 3, col: 4, colSpan: 1, rowSpan: 1 })
    expect(cell('done')).toMatchObject({ row: 1, col: 5, colSpan: 1, rowSpan: 3 })
  })

  it('gives one row for a flat board', () => {
    expect(headerRows([col('a'), col('b')]).map((r) => r.map((c) => c.rowSpan))).toEqual([[1, 1]])
  })
})

describe('wip', () => {
  it('turns over only past the limit', () => {
    expect(wip(col('a', [], { cardCount: 3, wipLimit: 3 }))).toEqual({ count: 3, limit: 3, over: false })
    expect(wip(col('a', [], { cardCount: 4, wipLimit: 3 })).over).toBe(true)
    expect(wip(col('a', [], { cardCount: 9 })).over).toBe(false)
  })
})

const card = (extra: Partial<BoardCardDto> = {}): BoardCardDto => ({
  itemId: 'i1',
  key: 'PAN-1',
  title: 'Ship it',
  itemTypeId: 'story',
  stateId: 'active',
  columnId: 'release',
  laneId: 'lane',
  version: 1,
  rank: 'a',
  assigneeId: null,
  tags: [],
  storyPoints: null,
  remainingWork: null,
  dueDate: null,
  childCount: 0,
  childDoneCount: 0,
  styleColor: null,
  custom: {},
  ...extra,
})

describe('groupCards', () => {
  it('groups by leaf and lane, keeping the order', () => {
    const cells = groupCards([card({ key: 'A' }), card({ key: 'B', laneId: 'other' }), card({ key: 'C' })])
    expect(cells.get('release:lane')!.map((c) => c.key)).toEqual(['A', 'C'])
    expect(cells.get('release:other')!.map((c) => c.key)).toEqual(['B'])
  })
})

const story = (transitions: ItemTypeDto['transitions']) =>
  ({
    id: 'story',
    states: ['new', 'active', 'resolved', 'closed'].map((id) => ({ id, name: id })),
    transitions,
  }) as unknown as ItemTypeDto
const leaf = (id: string, stateId?: string) => col(id, [], { mappings: stateId ? [{ itemTypeId: 'story', stateId }] : [] })

describe('resolveDrop', () => {
  const free = story([])

  it('does nothing on the same cell', () => {
    expect(resolveDrop(card(), leaf('release', 'active'), 'lane', free)).toEqual({ kind: 'same' })
  })

  it('refuses a leaf that maps no state for the type', () => {
    expect(resolveDrop(card(), leaf('x'), 'lane', free)).toEqual({ kind: 'not-mapped' })
  })

  it('moves between leaves sharing the state, and between lanes, without asking', () => {
    expect(resolveDrop(card(), leaf('monitoring', 'active'), 'lane', free)).toEqual({ kind: 'move', stateId: 'active', reasons: [] })
    expect(resolveDrop(card(), leaf('release', 'active'), 'other', free)).toEqual({ kind: 'move', stateId: 'active', reasons: [] })
  })

  it('follows the workflow and offers its reasons', () => {
    const type = story([{ fromStateId: 'active', toStateId: 'resolved', reasons: ['Fixed'] }])
    expect(resolveDrop(card(), leaf('done', 'resolved'), 'lane', type)).toEqual({ kind: 'move', stateId: 'resolved', reasons: ['Fixed'] })
    expect(resolveDrop(card(), leaf('closed', 'closed'), 'lane', type)).toEqual({ kind: 'not-allowed' })
  })
})

describe('leafPaths', () => {
  it('names leaves with their groups', () => {
    expect(leafPaths(tree()).get('day1')).toBe('rollout › monitoring › day1')
    expect(leafPaths(tree()).get('new')).toBe('new')
  })
})

describe('columnMoves', () => {
  const flat = flattenColumns(tree())
  const moves = (id: string) => columnMoves(flat, flat.find((f) => f.column.id === id)!)

  it('flattens with depth', () => {
    expect(flat.map((f) => `${f.column.id}:${f.depth}`)).toEqual([
      'new:0', 'rollout:0', 'release:1', 'monitoring:1', 'day1:2', 'week1:2', 'done:0',
    ])
  })

  it('moves among siblings, indents under the previous one and outdents after the parent', () => {
    expect(moves('new')).toEqual({ up: null, down: { parentId: null, position: 1 }, indent: null, outdent: null })
    expect(moves('done').indent).toEqual({ parentId: 'rollout', position: 2 })
    expect(moves('week1')).toMatchObject({ up: { parentId: 'monitoring', position: 0 }, outdent: { parentId: 'rollout', position: 2 } })
    expect(moves('release').outdent).toEqual({ parentId: null, position: 2 })
  })
})

describe('board picker', () => {
  const levels = [
    { id: 'epics', name: 'Epics', kind: 'portfolio', position: 0 },
    { id: 'stories', name: 'Stories', kind: 'requirement', position: 1 },
  ] as BacklogLevelDto[]
  const board = (id: string, backlogLevelId: string, isDefault: boolean, pos: number) =>
    ({ id, backlogLevelId, isDefault, position: pos, kind: 'kanban', name: id }) as BoardSummaryDto
  const boards = [board('extra', 'stories', false, 0), board('stories', 'stories', true, 1), board('epics', 'epics', true, 0)]

  it('groups by level with the default board first', () => {
    expect(boardGroups(boards, levels).map((g) => g.boards.map((b) => b.id))).toEqual([['epics'], ['stories', 'extra']])
  })

  it('lands on the requirement level default board, else the first', () => {
    expect(landingBoard(boards, levels)?.id).toBe('stories')
    expect(landingBoard([boards[2]], levels)?.id).toBe('epics')
  })
})
