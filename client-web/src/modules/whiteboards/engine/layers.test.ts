import { describe, expect, it } from 'vitest'
import type { BoardItem } from './model'
import { registerBuiltins } from './builtins'
import { ItemStore } from './store'

const sticky = (id: string, layer?: string): BoardItem =>
  ({ id, type: 'sticky', x: 0, y: 0, w: 100, h: 100, rotation: 0, z: 1, ...(layer ? { layer } : {}), data: {} }) as BoardItem

describe('layers', () => {
  registerBuiltins()

  it('hides the items of a hidden layer and keeps those of a locked one from being picked', () => {
    const store = new ItemStore([sticky('a'), sticky('b', 'h'), sticky('c', 'l')])
    store.setLayers([{ id: 'h', name: 'H', hidden: true }, { id: 'l', name: 'L', locked: true }])
    expect(['a', 'b', 'c'].map((id) => store.isHidden(id))).toEqual([false, true, false])
    expect(['a', 'b', 'c'].map((id) => store.isLayerLocked(store.get(id)!))).toEqual([false, false, true])
    store.setLayers([{ id: 'h', name: 'H' }])
    expect(store.isHidden('b')).toBe(false)
  })
})
