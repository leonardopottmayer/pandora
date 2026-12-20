import { describe, expect, it } from 'vitest'
import { cleanWords, filterReason, formatDuration, groupStories } from './radar'
import type { FeedItemDto } from '../models'

describe('radar lib', () => {
  it('formats durations like a player', () => {
    expect(formatDuration(65)).toBe('1:05')
    expect(formatDuration(3723)).toBe('1:02:03')
    expect(formatDuration(null)).toBeNull()
    expect(formatDuration(0)).toBeNull()
  })

  it('splits the filter reason into a key and the word', () => {
    expect(filterReason('short')).toEqual({ key: 'radar.filterReasons.short', word: undefined })
    expect(filterReason('blocked:crypto')).toEqual({ key: 'radar.filterReasons.blocked', word: 'crypto' })
  })

  it('cleans typed words', () => {
    expect(cleanWords([' .NET ', 'dotnet', '.net', ''])).toEqual(['.NET', 'dotnet'])
  })

  it('shows a story once, led by its first item', () => {
    const item = (id: string, storyId: string | null) => ({ id, storyId }) as FeedItemDto
    const groups = groupStories([item('a', 's1'), item('b', null), item('c', 's1'), item('d', 's2')])
    expect(groups.map((g) => [g.item.id, g.others.map((o) => o.id)])).toEqual([
      ['a', ['c']],
      ['b', []],
      ['d', []],
    ])
  })
})
