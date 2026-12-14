import { describe, expect, it } from 'vitest'
import { cardAnswer, cardTitle, sourcePages } from './cards'

describe('cardTitle', () => {
  it('reads the front, question or prompt', () => {
    expect(cardTitle({ front: 'f', back: 'b' })).toBe('f')
    expect(cardTitle({ question: 'q', answer: 'a' })).toBe('q')
    expect(cardTitle({ prompt: 'p', keyPoints: ['k'] })).toBe('p')
  })
})

describe('cardAnswer', () => {
  it('reads the back, the right options, the answer or the key points', () => {
    expect(cardAnswer({ front: 'f', back: 'b' })).toBe('b')
    expect(cardAnswer({ question: 'q', options: ['a', 'b', 'c'], correct: [0, 2] })).toBe('a · c')
    expect(cardAnswer({ question: 'q', answer: '443' })).toBe('443')
    expect(cardAnswer({ prompt: 'p', keyPoints: ['x', 'y'] })).toBe('x · y')
  })
})

describe('sourcePages', () => {
  it('lists each page once', () => {
    const page = (pageId: string) => ({ pageId, title: pageId, version: 1, versionSeen: null, changed: false })
    const source = (pages: ReturnType<typeof page>[]) =>
      ({ id: 's', kind: 'folder' as const, notesId: 'n', includeChildren: false, available: true, name: 'n', pages })
    expect(sourcePages([source([page('a'), page('b')]), source([page('b'), page('c')])]).map((p) => p.pageId)).toEqual(['a', 'b', 'c'])
  })
})
