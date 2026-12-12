import { describe, expect, it } from 'vitest'
import { registerBuiltins } from './builtins'
import { copyOf, pasted } from './clipboard'
import type { BoardItem } from './model'
import { ItemStore } from './store'

registerBuiltins()

const box = (id: string, x: number, fields: Partial<BoardItem> = {}): BoardItem =>
  ({ id, type: 'sticky', x, y: 0, w: 100, h: 100, rotation: 0, z: 1, data: {}, ...fields })
const group = (id: string): BoardItem => ({ id, type: 'group', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: 5, data: {} })
const connector = (from: string, to: string): BoardItem =>
  ({ id: 'c', type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: 9, data: { from: { item: from }, to: { item: to } } })

describe('groups', () => {
  it('take the box around their members, and follow them', () => {
    const store = new ItemStore([group('g'), box('a', 0, { parent: 'g' }), box('b', 300, { parent: 'g' })])
    expect(store.get('g')).toMatchObject({ x: 0, y: 0, w: 400, h: 100 })
    store.set(box('b', 500, { parent: 'g' }))
    expect(store.get('g')!.w).toBe(600)
    expect(store.descendants(['g']).map((i) => i.id).sort()).toEqual(['a', 'b'])
  })
})

describe('copy and paste', () => {
  it('takes what a group holds and the connectors on it, with new ids linked to each other', () => {
    const store = new ItemStore([group('g'), box('a', 0, { parent: 'g' }), box('b', 300, { parent: 'g' }), connector('a', 'b')])
    const copied = copyOf(['g'], store)
    expect(copied.map((i) => i.id).sort()).toEqual(['a', 'b', 'c', 'g'])
    const added = pasted(copied, 20, 20, 10)
    const ids = new Set(added.map((i) => i.id))
    expect(['a', 'b', 'c', 'g'].some((id) => ids.has(id))).toBe(false)
    const c = added.find((i) => i.type === 'connector')!
    expect(ids.has((c.data.from as { item: string }).item)).toBe(true)
    expect(added.filter((i) => i.type === 'sticky').every((i) => ids.has(i.parent!) && i.x % 100 === 20)).toBe(true)
  })

  it('frees a connector end left behind', () => {
    const store = new ItemStore([box('a', 0), box('b', 300), connector('a', 'b')])
    const copied = copyOf(['a'], store)
    const c = copied.find((i) => i.type === 'connector') as { data: { to: unknown } }
    expect(c.data.to).toMatchObject({ x: expect.any(Number), y: expect.any(Number) })
  })
})
