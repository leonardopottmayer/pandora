import { describe, expect, it } from 'vitest'
import type { IterationDto, SprintDto } from '../models'
import { capacityBars, closeTargets, defaultSprint, dropNeighbours, flattenIterations, iterationOptions } from './planning'

const it_ = (id: string, extra: Partial<IterationDto> = {}): IterationDto => ({
  id,
  parentId: null,
  name: id,
  startDate: null,
  endDate: null,
  goal: null,
  state: 'planned',
  daysOff: [],
  position: 0,
  path: id,
  isSprint: false,
  children: [],
  ...extra,
})
const sprint = (id: string, startDate: string, state: IterationDto['state'], position = 0) =>
  it_(id, { startDate, endDate: startDate, state, isSprint: true, position, path: `2026 › ${id}`, parentId: '2026' })

describe('dropNeighbours', () => {
  const list = ['a', 'b', 'c', 'd']

  it('puts a row dropped lower right after the target', () => {
    expect(dropNeighbours(list, 0, 2)).toEqual({ after: 'c', before: 'd' })
  })

  it('puts a row dropped higher right before the target', () => {
    expect(dropNeighbours(list, 3, 1)).toEqual({ after: 'a', before: 'b' })
  })

  it('opens the ends at the top and the bottom', () => {
    expect(dropNeighbours(list, 2, 0)).toEqual({ after: undefined, before: 'a' })
    expect(dropNeighbours(list, 0, 3)).toEqual({ after: 'd', before: undefined })
  })

  it('does nothing on itself or outside the list', () => {
    expect(dropNeighbours(list, 1, 1)).toBeNull()
    expect(dropNeighbours(list, 1, 4)).toBeNull()
  })
})

describe('sprints', () => {
  const tree = [
    it_('2026', {
      children: [sprint('S3', '2026-03-01', 'planned', 2), sprint('S1', '2026-01-01', 'closed', 0), sprint('S2', '2026-02-01', 'planned', 1)],
    }),
  ]

  it('opens the active sprint first', () => {
    const withActive = [it_('2026', { children: [...tree[0].children, sprint('S9', '2026-09-01', 'active', 3)] })]
    expect(defaultSprint(withActive)?.id).toBe('S9')
  })

  it('then the next planned one, else none', () => {
    expect(defaultSprint(tree)?.id).toBe('S2')
    expect(defaultSprint([it_('2026')])).toBeUndefined()
  })

  it('flattens the tree depth-first in position order', () => {
    expect(flattenIterations(tree).map((f) => [f.column.id, f.depth])).toEqual([
      ['2026', 0],
      ['S1', 1],
      ['S2', 1],
      ['S3', 1],
    ])
  })

  it('offers paths and disables closed iterations except the current one', () => {
    const options = iterationOptions(tree, 'S1')
    expect(options.find((o) => o.value === 'S2')).toEqual({ value: 'S2', label: '2026 › S2', disabled: false })
    expect(options.find((o) => o.value === 'S1')?.disabled).toBe(false)
    expect(iterationOptions(tree, null).find((o) => o.value === 'S1')?.disabled).toBe(true)
  })

  it('moves a closing sprint to the other open sprints, earliest first', () => {
    const closing = tree[0].children[2]
    expect(closeTargets(tree, closing).map((s) => s.id)).toEqual(['S3'])
  })
})

describe('capacityBars', () => {
  const base = {
    capacity: [
      { userId: 'ana', hoursPerDay: 6, daysOff: [], capacityHours: 60 },
      { userId: 'bia', hoursPerDay: 4, daysOff: [], capacityHours: 20 },
    ],
    planned: [
      { userId: 'ana', remainingWork: 30 },
      { userId: 'bia', remainingWork: 25 },
      { userId: null, remainingWork: 5 },
    ],
    totalCapacityHours: 80,
    totalRemainingWork: 60,
  } as unknown as SprintDto

  it('compares planned work with capacity per member, unassigned included', () => {
    const { members, total } = capacityBars(base)
    expect(members).toEqual([
      { userId: 'ana', capacity: 60, planned: 30, percent: 50, over: false },
      { userId: 'bia', capacity: 20, planned: 25, percent: 100, over: true },
      { userId: null, capacity: 0, planned: 5, percent: 100, over: true },
    ])
    expect(total).toMatchObject({ capacity: 80, planned: 60, percent: 75, over: false })
  })
})
