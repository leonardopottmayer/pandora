import { describe, expect, it } from 'vitest'
import type { GlobalToken } from 'antd'
import { budgetColor } from './budgets'

const token = { colorPrimary: 'primary', colorWarning: 'warning', colorError: 'error' } as GlobalToken

describe('budgetColor', () => {
  it('warns from 80% and errs from 100%', () => {
    expect(budgetColor(79, 100, token)).toBe('primary')
    expect(budgetColor(80, 100, token)).toBe('warning')
    expect(budgetColor(100, 100, token)).toBe('error')
  })
})
