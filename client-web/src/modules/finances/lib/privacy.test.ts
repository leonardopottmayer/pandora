import { afterEach, describe, expect, it, vi } from 'vitest'

describe('privacy mode', () => {
  afterEach(() => {
    localStorage.removeItem('finances.hideAmounts')
    vi.resetModules()
  })

  it('masks money once hidden in this browser', async () => {
    localStorage.setItem('finances.hideAmounts', '1')
    const { formatMoney, formatMoneyCompact } = await import('./format')
    expect(formatMoney(1234.5, 'BRL')).toMatch(/^R\$\s••••$/)
    expect(formatMoneyCompact(1234.5, 'BRL')).toMatch(/^R\$\s••••$/)
  })

  it('shows money otherwise', async () => {
    const { formatMoney } = await import('./format')
    expect(formatMoney(1234.5, 'BRL')).not.toContain('••••')
  })
})
