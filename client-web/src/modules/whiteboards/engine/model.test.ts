import { describe, it, expect } from 'vitest'
import { newId, parseDocument } from './model'
import { resize } from './transform'

describe('parseDocument', () => {
  it('keeps the items it cannot place, untouched, for the save', () => {
    const sticky = { id: 'a', type: 'sticky', x: 0, y: 0, w: 200, h: 200, rotation: 0, z: 1, data: { text: [] } }
    const connector = { id: 'c', type: 'connector', z: 2, data: { from: { item: 'a' } } }
    const { items, kept, board } = parseDocument({ version: 1, board: { background: 'blue' }, items: [sticky, connector, { id: 'a', type: 'x' }] })
    expect(items.map((i) => i.id)).toEqual(['a'])
    expect(kept).toEqual([connector])
    expect(board).toEqual({ background: 'blue' })
  })
})

describe('resize', () => {
  it('keeps the opposite corner where it was', () => {
    const box = resize({ x: 0, y: 0, w: 100, h: 50, rotation: 0 }, 'se', { x: 150, y: 80 }, false)
    expect(box).toEqual({ x: 0, y: 0, w: 150, h: 80, rotation: 0 })
  })
})

it('makes ids of 12 letters and digits', () => {
  expect(newId()).toMatch(/^[a-z0-9]{12}$/)
})
