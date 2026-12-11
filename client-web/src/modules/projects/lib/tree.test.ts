import { describe, expect, it } from 'vitest'
import type { WorkItemSummaryDto } from '../models'
import { buildTree, subtreeIds } from './tree'

const item = (id: string, number: number, parentId: string | null = null) =>
  ({ id, number, parentId, key: `PAN-${number}`, title: id }) as WorkItemSummaryDto

describe('buildTree', () => {
  it('nests by parent and keeps orphans as roots', () => {
    const tree = buildTree([item('task', 3, 'story'), item('story', 2, 'epic'), item('epic', 1), item('orphan', 4, 'gone')])

    expect(tree.map((n) => n.id)).toEqual(['epic', 'orphan'])
    expect(tree[0].children?.[0].children?.[0].id).toBe('task')
  })
})

describe('subtreeIds', () => {
  it('collects the item and all its descendants', () => {
    const items = [item('epic', 1), item('story', 2, 'epic'), item('task', 3, 'story'), item('other', 4)]

    expect([...subtreeIds(items, 'epic')].sort()).toEqual(['epic', 'story', 'task'])
  })
})
