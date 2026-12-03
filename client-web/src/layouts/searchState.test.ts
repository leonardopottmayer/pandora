import { beforeEach, describe, expect, it } from 'vitest'
import { loadRecent, matches, saveRecent } from './searchState'

describe('searchState', () => {
  beforeEach(() => localStorage.clear())

  it('matches every word, ignoring case, accents and order', () => {
    expect(matches('transacoes', 'Finanças Transações')).toBe(true)
    expect(matches('fin trans', 'Finanças Transações')).toBe(true)
    expect(matches('  ', 'Anything')).toBe(true)
    expect(matches('fin agenda', 'Finanças Transações')).toBe(false)
  })

  it('keeps the last five screens, newest first, without repeats', () => {
    ;['/a', '/b', '/c', '/d', '/e', '/f', '/b'].forEach(saveRecent)
    expect(loadRecent()).toEqual(['/b', '/f', '/e', '/d', '/c'])
    localStorage.setItem('pandora.search_recent', 'not json')
    expect(loadRecent()).toEqual([])
  })
})
