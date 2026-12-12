import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { placeSequence, sequenceType, stepsOf } from './sequence'

const diagram = (steps: object[], fragments: object[] = []): BoardItem =>
  ({
    id: 'q', type: 'sequence', x: 0, y: 0, w: 400, h: 200, rotation: 0, z: 1,
    data: { participants: [{ id: 'a', name: 'A' }, { id: 'b', name: 'B' }], steps, fragments },
  }) as BoardItem

describe('sequence', () => {
  it('opens a bar on a call and closes it on the reply', () => {
    const item = diagram([
      { id: 's1', kind: 'sync', from: 'a', to: 'b' },
      { id: 's2', kind: 'reply', from: 'b', to: 'a' },
    ])
    const placed = placeSequence(item)
    expect(placed.activations).toEqual([{ participant: 'b', top: placed.y.get('s1'), bottom: placed.y.get('s2'), depth: 0 }])
    expect(placed.x.get('a')).toBe(100)
  })

  it('leaves room for a fragment header and its else branch', () => {
    const plain = placeSequence(diagram([{ id: 's1', kind: 'sync', from: 'a', to: 'b' }, { id: 's2', kind: 'reply', from: 'b', to: 'a' }]))
    const framed = placeSequence(
      diagram([{ id: 's1', kind: 'sync', from: 'a', to: 'b' }, { id: 's2', kind: 'reply', from: 'b', to: 'a' }], [
        { id: 'f', kind: 'alt', from: 's1', to: 's2', branches: [{ step: 's2', label: 'else' }] },
      ]),
    )
    expect(framed.fragments).toHaveLength(1)
    expect(framed.fragments[0].dividers).toHaveLength(1)
    expect(framed.height).toBeGreaterThan(plain.height)
  })

  it('adds the next message on Enter, carrying on from the last one', () => {
    const item = diagram([{ id: 's1', kind: 'sync', from: 'a', to: 'b' }])
    const next = sequenceType.nextTitle!(item, 's:s1', 'enter')!
    const steps = stepsOf({ ...item, data: next.data! })
    expect(steps[1]).toMatchObject({ kind: 'sync', from: 'b', to: 'a' })
    expect(next.key).toBe(`s:${steps[1].id}`)
    expect(sequenceType.nextTitle!(item, 'p:b', 'tab')).toEqual({ key: 's:s1' })
  })

  it('keeps participant names from going empty', () => {
    const item = diagram([])
    expect(sequenceType.withTitle!(item, 'p:a', '  ')).toBe(item.data)
  })
})
