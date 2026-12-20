import { describe, expect, it } from 'vitest'
import { cleanWords, filterReason, formatDuration } from './radar'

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
})
