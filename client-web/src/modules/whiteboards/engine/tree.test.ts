import { describe, expect, it } from 'vitest'
import type { BoardItem } from './model'
import { registerBuiltins } from './builtins'
import { ItemStore } from './store'
import { treeMoves } from './tree'

const node = (id: string, x: number, y: number, tree: BoardItem['tree']): BoardItem =>
  ({ id, type: 'sticky', x, y, w: 100, h: 100, rotation: 0, z: 1, tree, data: {} }) as BoardItem

describe('trees', () => {
  registerBuiltins()

  it('places children to the right of the root, centred and in their order', () => {
    const store = new ItemStore([node('r', 0, 0, { layout: 'right' }), node('a', 500, -9, { parent: 'r' }), node('b', 500, 9, { parent: 'r' })])
    for (const patch of treeMoves(store)) store.set({ ...store.get(patch.id)!, ...patch.after })
    expect([store.get('a')!.x, store.get('a')!.y]).toEqual([180, -60])
    expect([store.get('b')!.x, store.get('b')!.y]).toEqual([180, 60])
  })

  it('places them down for an org chart, and leaves a collapsed branch alone', () => {
    const store = new ItemStore([node('r', 0, 0, { layout: 'down' }), node('a', 9, 9, { parent: 'r', collapsed: true }), node('k', 9, 9, { parent: 'a' })])
    const moves = treeMoves(store)
    expect(moves.map((m) => [m.id, m.after.x, m.after.y])).toEqual([['a', 0, 160]])
    expect(store.isHidden('k')).toBe(true)
  })
})
