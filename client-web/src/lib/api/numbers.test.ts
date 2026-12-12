import { describe, it, expect } from 'vitest'
import { withNumbers } from './numbers'

describe('withNumbers', () => {
  const fields = new Set(['amount', 'balances', 'sums'])

  it('turns the named decimal strings into numbers at any depth', () => {
    const data = { items: [{ amount: '149.90', description: '42', nested: { amount: '-3' } }] }
    expect(withNumbers(data, fields)).toEqual({ items: [{ amount: 149.9, description: '42', nested: { amount: -3 } }] })
  })

  it('converts series and keyed sums, keeps nulls and text', () => {
    expect(withNumbers({ balances: ['1.50', '2'], sums: { a: '7.50' }, amount: null }, fields)).toEqual({
      balances: [1.5, 2],
      sums: { a: 7.5 },
      amount: null,
    })
    expect(withNumbers({ amount: 'n/a' }, fields)).toEqual({ amount: 'n/a' })
  })
})
