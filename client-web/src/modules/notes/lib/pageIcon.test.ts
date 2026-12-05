import { describe, expect, it } from 'vitest'
import { encodeIcon, iconText, normalizeIcon, parseIcon, recolorIcon } from './pageIcon'

describe('normalizeIcon', () => {
  it('keeps a single emoji', () => {
    expect(normalizeIcon('📚')).toBe('📚')
  })

  it('keeps a multi-codepoint emoji whole', () => {
    // Slicing by index would leave half of these behind.
    expect(normalizeIcon('👨‍👩‍👧')).toBe('👨‍👩‍👧')
    expect(normalizeIcon('🇧🇷')).toBe('🇧🇷')
    expect(normalizeIcon('👍🏽')).toBe('👍🏽')
  })

  it('takes only the first grapheme, so the field cannot become a second title', () => {
    expect(normalizeIcon('📚📝')).toBe('📚')
    expect(normalizeIcon('notas')).toBe('n')
  })

  it('trims, and reads blank as no icon', () => {
    expect(normalizeIcon('  🎯  ')).toBe('🎯')
    expect(normalizeIcon('')).toBeNull()
    expect(normalizeIcon('   ')).toBeNull()
  })
})

describe('parseIcon / encodeIcon', () => {
  it('reads each kind and writes it back the same', () => {
    for (const icon of ['📚', 'ant:RocketOutlined', 'ant:RocketOutlined:blue', 'fas:house:red', 'fab:github', 'media:01a1d775-61f4-7d2c-afff-b050a3bdc4d0']) {
      expect(encodeIcon(parseIcon(icon)!)).toBe(icon)
    }
    expect(parseIcon('far:star:pink')).toEqual({ kind: 'fa', pack: 'far', name: 'star', color: 'pink' })
    expect(parseIcon(null)).toBeNull()
  })

  it('drops an unknown color and refuses what does not fit the column', () => {
    expect(parseIcon('ant:StarFilled:teal')).toEqual({ kind: 'ant', name: 'StarFilled', color: null })
    expect(encodeIcon({ kind: 'fa', pack: 'fas', name: 'x'.repeat(50), color: null })).toBeNull()
  })

  it('has a text form only for an emoji, and recolors only library icons', () => {
    expect(iconText('📚')).toBe('📚')
    expect(iconText('fas:house')).toBeNull()
    expect(recolorIcon('fas:house:red', 'blue')).toBe('fas:house:blue')
    expect(recolorIcon('fas:house:red', null)).toBe('fas:house')
    expect(recolorIcon('📚', 'blue')).toBe('📚')
  })
})
