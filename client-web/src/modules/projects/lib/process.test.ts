import { describe, expect, it } from 'vitest'
import type { ItemTypeDto, StateDto, TransitionDto } from '../models'
import { allowedStates, moveId, reasonsFor } from './process'

describe('moveId', () => {
  it('swaps with the neighbor and ignores moves past the ends', () => {
    expect(moveId(['a', 'b', 'c'], 1, -1)).toEqual(['b', 'a', 'c'])
    expect(moveId(['a', 'b', 'c'], 1, 1)).toEqual(['a', 'c', 'b'])
    expect(moveId(['a', 'b'], 0, -1)).toEqual(['a', 'b'])
  })
})

const state = (id: string) => ({ id, name: id }) as StateDto
const type = (transitions: TransitionDto[]) =>
  ({ id: 't', states: [state('new'), state('active'), state('done')], transitions }) as unknown as ItemTypeDto

describe('allowedStates', () => {
  it('allows every state with no transitions or on create', () => {
    const withMoves = type([{ fromStateId: 'new', toStateId: 'active', reasons: [] }])

    expect(allowedStates(type([]), 'new').map((s) => s.id)).toEqual(['new', 'active', 'done'])
    expect(allowedStates(withMoves, null).map((s) => s.id)).toEqual(['new', 'active', 'done'])
  })

  it('keeps the current state and the targets of its transitions', () => {
    const withMoves = type([
      { fromStateId: 'new', toStateId: 'active', reasons: [] },
      { fromStateId: 'active', toStateId: 'done', reasons: [] },
    ])

    expect(allowedStates(withMoves, 'new').map((s) => s.id)).toEqual(['new', 'active'])
    expect(allowedStates(withMoves, 'done').map((s) => s.id)).toEqual(['done'])
  })
})

describe('reasonsFor', () => {
  const withReasons = type([{ fromStateId: 'active', toStateId: 'done', reasons: ['Fixed', "Won't fix"] }])

  it('gives the transition reasons', () => {
    expect(reasonsFor(withReasons, 'active', 'done')).toEqual(['Fixed', "Won't fix"])
  })

  it('gives none when the state stays, on create or without a transition', () => {
    expect(reasonsFor(withReasons, 'done', 'done')).toEqual([])
    expect(reasonsFor(withReasons, null, 'done')).toEqual([])
    expect(reasonsFor(withReasons, 'new', 'done')).toEqual([])
  })
})
