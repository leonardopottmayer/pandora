import { describe, expect, it } from 'vitest'
import { DEFAULT_SCENARIO, annualRate, fromApplication, monthsOf, regressiveRate, simulate, solve, type Scenario } from './calculator'

const base: Scenario = {
  ...DEFAULT_SCENARIO,
  initial: 0,
  contribution: 0,
  rateKind: 'pre',
  rate: 0,
  tax: 'exempt',
  term: 12,
  termUnit: 'months',
  goal: 0,
}
const at = (s: Partial<Scenario>) => ({ ...base, ...s })
const net = (s: Partial<Scenario>, start = 1) => simulate(at(s), start).final.net

describe('calculator', () => {
  it('compounds a pre-fixed yearly rate month by month', () => {
    expect(net({ initial: 1000, rate: 12, term: 24 })).toBeCloseTo(1000 * 1.12 ** 2, 6)
  })

  it('takes contributions at the end or the start of the month', () => {
    const annuity = (100 * (1.01 ** 12 - 1)) / 0.01
    expect(net({ contribution: 100, rate: 1, ratePeriod: 'month' })).toBeCloseTo(annuity, 6)
    expect(net({ contribution: 100, rate: 1, ratePeriod: 'month', contributionAt: 'start' })).toBeCloseTo(annuity * 1.01, 6)
  })

  it('raises the contribution every 12 months and adds the yearly extra in its month', () => {
    expect(net({ contribution: 100, raise: 10, term: 24 })).toBeCloseTo(1200 + 1320, 6)
    expect(net({ contribution: 100, extraMonth: 12, extraAmount: 500 })).toBeCloseTo(1700, 6)
    expect(net({ contribution: 100, extraMonth: 12, extraAmount: 500 }, 2)).toBeCloseTo(1700, 6)
    expect(net({ contribution: 100, extraMonth: 12, extraAmount: 500, term: 11 }, 2)).toBeCloseTo(1600, 6)
  })

  it('works out % of the CDI over 252 business days and index plus spread', () => {
    expect(annualRate(at({ rateKind: 'cdi', rate: 100, cdi: 10 }))).toBeCloseTo(0.1, 10)
    expect(annualRate(at({ rateKind: 'cdi', rate: 110, cdi: 10 }))).toBeCloseTo(((1 + (1.1 ** (1 / 252) - 1) * 1.1) ** 252) - 1, 10)
    expect(annualRate(at({ rateKind: 'cdi-plus', rate: 5, cdi: 10 }))).toBeCloseTo(0.155, 10)
    expect(annualRate(at({ rateKind: 'ipca-plus', rate: 6, ipca: 4 }))).toBeCloseTo(1.04 * 1.06 - 1, 10)
  })

  it('taxes each lot by its own age', () => {
    expect([6, 7, 12, 13, 24, 25].map(regressiveRate)).toEqual([0.225, 0.2, 0.2, 0.175, 0.175, 0.15])
    const gain = (n: number) => 1000 * 1.01 ** n - 1000
    const taxed = { initial: 1000, rate: 1, ratePeriod: 'month' as const, tax: 'regressive' as const }
    expect(simulate(at({ ...taxed, term: 3 }), 1).final.tax).toBeCloseTo(gain(3) * 0.225, 6)
    expect(simulate(at({ ...taxed, term: 30 }), 1).final.tax).toBeCloseTo(gain(30) * 0.15, 6)
    // An application already 25 months old pays 15% even on a short term, on the gain over its cost.
    expect(simulate(at({ ...taxed, term: 1, initialCost: 900, initialAgeMonths: 25 }), 1).final.tax).toBeCloseTo((1010 - 900) * 0.15, 6)
  })

  it('takes come-cotas in May and November and tops it up on redemption', () => {
    const r = simulate(at({ initial: 1000, rate: 1, ratePeriod: 'month', tax: 'fund', term: 6 }), 1).final
    const may = 1000 * 1.01 ** 5
    const cut = (may - 1000) * 0.15
    const value = (may - cut) * 1.01
    expect(r.tax).toBeCloseTo((value + cut - 1000) * 0.225, 6)
    expect(r.net).toBeCloseTo(value - ((value + cut - 1000) * 0.225 - cut), 6)
    expect(r.gross - r.tax).toBeCloseTo(r.net, 6)
  })

  it('shows the taxed rate an exempt one equals (24 months still pays 17.5%)', () => {
    const { equivalentTaxedRate } = solve(at({ initial: 1000, rate: 10, term: 24 }), 1)
    expect(equivalentTaxedRate).toBeCloseTo((Math.sqrt(1 + 0.21 / 0.825) - 1) * 100, 4)
  })

  it('deflates by the expected IPCA', () => {
    expect(simulate(at({ initial: 1000, ipca: 4.5, term: 24 }), 1).final.netReal).toBeCloseTo(1000 / 1.045 ** 2, 6)
  })

  it.each(['contribution', 'initial', 'rate'] as const)('solves the %s that reaches the goal', (field) => {
    const s = at({ solveFor: field, initial: 5000, contribution: 500, rateKind: 'cdi', rate: 100, cdi: 12, tax: 'regressive', term: 5, termUnit: 'years', goal: 80000 })
    const { scenario, simulation, unreachable } = solve(s, 3)
    expect(unreachable).toBe(false)
    expect(simulation.final.net).toBeCloseTo(80000, 2)
    expect(scenario[field]).toBeGreaterThan(0)
  })

  it('solves the term as the first month that reaches the goal, in today\'s money when asked', () => {
    const s = at({ solveFor: 'months', initial: 1000, contribution: 300, rate: 10, ipca: 5, goalReal: true, goal: 20000 })
    const { scenario, unreachable } = solve(s, 1)
    expect(unreachable).toBe(false)
    const months = monthsOf(scenario)
    expect(simulate({ ...scenario, term: months }, 1).final.netReal).toBeGreaterThanOrEqual(20000)
    expect(simulate({ ...scenario, term: months - 1 }, 1).final.netReal).toBeLessThan(20000)
  })

  it('says when the goal cannot be reached', () => {
    expect(solve(at({ solveFor: 'months', initial: 100, goal: 1000 }), 1).unreachable).toBe(true)
    expect(solve(at({ solveFor: 'contribution', term: 0, goal: 1000 }), 1).unreachable).toBe(true)
  })

  it('counts how long a withdrawal lasts', () => {
    expect(simulate(at({ initial: 1200, term: 0, withdrawal: 100 }), 1).withdrawalMonths).toBe(12)
    expect(simulate(at({ initial: 100000, rate: 12, term: 0, withdrawal: 100 }), 1).withdrawalMonths).toBeNull()
  })

  it('marks when the month\'s interest beats the contribution', () => {
    const r = simulate(at({ initial: 10000, contribution: 50, rate: 1, ratePeriod: 'month' }), 1)
    expect(r.interestBeatsContribution).toBe(1)
  })
})

describe('fromApplication', () => {
  const app = { currentValue: 1100, investedAmount: 1000, costBasis: 1000, appliedOn: '2025-06-03', maturityOn: '2027-06-03', indexPercent: null, spreadRate: null }
  it('fills value, cost, age, term and the rate from the index', () => {
    expect(fromApplication({ ...app, index: 'cdi', indexPercent: 110 }, '2026-12-03')).toMatchObject({
      rateKind: 'cdi', rate: 110, initial: 1100, initialCost: 1000, initialAgeMonths: 18, term: 6, termUnit: 'months', contribution: 0,
    })
    expect(fromApplication({ ...app, index: 'ipca', spreadRate: 6.5 }, '2026-12-03')).toMatchObject({ rateKind: 'ipca-plus', rate: 6.5 })
    expect(fromApplication({ ...app, index: 'cdi', spreadRate: 1 }, '2026-12-03')).toMatchObject({ rateKind: 'cdi-plus', rate: 1 })
    expect(fromApplication({ ...app, index: 'other' }, '2026-12-03')).toBeNull()
  })
})
