import { describe, expect, it } from 'vitest'
import { readableOn } from './icons'

describe('readableOn', () => {
  it('swaps a logo too close to the background for the ink', () => {
    expect(readableOn('#000000', '#1f1f1f', 'ink')).toBe('ink')
    expect(readableOn('#eef1f3', '#ffffff', 'ink')).toBe('ink')
    expect(readableOn('#F38020', '#1f1f1f', 'ink')).toBe('#F38020')
    expect(readableOn('#000000', 'rgba(0,0,0,0.5)', 'ink')).toBe('#000000')
  })
})
