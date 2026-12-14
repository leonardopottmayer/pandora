import { describe, expect, it } from 'vitest'
import type { TopicDto } from '../models'
import { topicTree, withDescendants } from './topicTree'

const topic = (id: string, parentId: string | null = null) => ({ id, name: id, parentId }) as TopicDto

describe('topicTree', () => {
  const list = [topic('tcp', 'net'), topic('net'), topic('handshake', 'tcp'), topic('orphan', 'archived'), topic('db')]

  it('nests children under their parent and keeps orphans at the top', () => {
    const tree = topicTree(list)
    expect(tree.map((x) => x.id)).toEqual(['net', 'orphan', 'db'])
    expect(tree[0].children?.[0].id).toBe('tcp')
    expect(tree[0].children?.[0].children?.[0].id).toBe('handshake')
  })

  it('finds a topic with everything below it', () => {
    expect([...withDescendants(list, 'net')].sort()).toEqual(['handshake', 'net', 'tcp'])
    expect([...withDescendants(list, 'db')]).toEqual(['db'])
  })
})
