import { describe, expect, it } from 'vitest'
import { cardTitle } from './cards'

describe('cardTitle', () => {
  it('reads the front, question or prompt', () => {
    expect(cardTitle({ front: 'f', back: 'b' })).toBe('f')
    expect(cardTitle({ question: 'q', answer: 'a' })).toBe('q')
    expect(cardTitle({ prompt: 'p', keyPoints: ['k'] })).toBe('p')
  })
})
