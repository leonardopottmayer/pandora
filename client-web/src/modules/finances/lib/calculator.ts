import dayjs from 'dayjs'
import type { PositionDto } from '../models'

// Investment calculator (docs/modules/finances/pt-BR/calculator.md). Pure functions; percentages are kept as
// typed (10 = 10%) and turned into fractions here.

export const SOLVE_FOR = ['final', 'contribution', 'months', 'rate', 'initial'] as const
export type SolveFor = (typeof SOLVE_FOR)[number]
export const RATE_KINDS = ['pre', 'cdi', 'cdi-plus', 'selic-plus', 'ipca-plus'] as const
export type RateKind = (typeof RATE_KINDS)[number]
export const TAX_KINDS = ['regressive', 'exempt', 'fund'] as const
export type TaxKind = (typeof TAX_KINDS)[number]

export interface Scenario {
  solveFor: SolveFor
  initial: number
  contribution: number
  contributionAt: 'start' | 'end'
  /** % a year the contribution grows every 12 months (CA-7). */
  raise: number
  /** Calendar month (1–12) of the yearly extra contribution, or null for none. */
  extraMonth: number | null
  extraAmount: number
  rateKind: RateKind
  /** `pre`: % a year or a month; `cdi`: % of the CDI; `*-plus`: % a year over the index. */
  rate: number
  ratePeriod: 'year' | 'month'
  cdi: number
  selic: number
  ipca: number
  tax: TaxKind
  term: number
  termUnit: 'months' | 'years'
  /** Net amount to reach; compared in today's money when `goalReal` (CA-8). */
  goal: number
  goalReal: boolean
  /** Monthly withdrawal after the term (CA-9); 0 for none. */
  withdrawal: number
  /** An existing application (CA-3): the cost and age of the initial amount. */
  initialCost?: number
  initialAgeMonths?: number
}

export const DEFAULT_SCENARIO: Scenario = {
  solveFor: 'final',
  initial: 10000,
  contribution: 1000,
  contributionAt: 'end',
  raise: 0,
  extraMonth: null,
  extraAmount: 0,
  rateKind: 'cdi',
  rate: 100,
  ratePeriod: 'year',
  cdi: 14.15,
  selic: 14.25,
  ipca: 4.5,
  tax: 'regressive',
  term: 10,
  termUnit: 'years',
  goal: 1000000,
  goalReal: false,
  withdrawal: 0,
}

/** 100 years: the longest term, and how long a withdrawal "lasts forever" (CA-8, CA-9). */
export const MAX_MONTHS = 1200

export interface MonthRow {
  month: number
  contributed: number
  gross: number
  tax: number
  net: number
  netReal: number
}

export interface Simulation {
  rows: MonthRow[]
  final: MonthRow
  /** First month whose interest beat that month's regular contribution, or null. */
  interestBeatsContribution: number | null
  /** First month the goal was reached (net, or net in today's money), or null. */
  goalReached: number | null
  /** Months the withdrawal is paid in full; null when it lasts past MAX_MONTHS or there is none. */
  withdrawalMonths: number | null
  /** Monthly withdrawal that keeps the final amount's buying power. */
  perpetualWithdrawal: number
}

interface Lot {
  principal: number
  value: number
  /** Value after the last come-cotas, which the next one measures from (CA-4). */
  base: number
  paid: number
  born: number
}

export const monthsOf = (s: Scenario) => Math.round(s.term * (s.termUnit === 'years' ? 12 : 1))

/** The yearly rate as a fraction (CA-2). */
export function annualRate(s: Scenario): number {
  const r = s.rate / 100
  switch (s.rateKind) {
    case 'pre':
      return s.ratePeriod === 'month' ? (1 + r) ** 12 - 1 : r
    case 'cdi': {
      const daily = (1 + s.cdi / 100) ** (1 / 252) - 1
      return (1 + daily * r) ** 252 - 1
    }
    case 'cdi-plus':
      return (1 + s.cdi / 100) * (1 + r) - 1
    case 'selic-plus':
      return (1 + s.selic / 100) * (1 + r) - 1
    case 'ipca-plus':
      return (1 + s.ipca / 100) * (1 + r) - 1
  }
}

export const monthlyRate = (s: Scenario) => (1 + annualRate(s)) ** (1 / 12) - 1

/** CA-3: the regressive table by the lot's age in months. */
export function regressiveRate(ageMonths: number): number {
  if (ageMonths <= 6) return 0.225
  if (ageMonths <= 12) return 0.2
  if (ageMonths <= 24) return 0.175
  return 0.15
}

function taxDue(lots: Lot[], month: number, kind: TaxKind): number {
  if (kind === 'exempt') return 0
  let tax = 0
  for (const lot of lots) {
    const rate = regressiveRate(month - lot.born)
    tax += kind === 'fund'
      ? Math.max(0, (lot.value + lot.paid - lot.principal) * rate - lot.paid)
      : Math.max(0, lot.value - lot.principal) * rate
  }
  return tax
}

/**
 * Runs the scenario month by month (CA-1). `detail` also works out the tax at every month, for the table and
 * the milestones; without it only the last month is taxed, which is what the solvers need.
 * ponytail: O(months × lots) with detail, fine up to MAX_MONTHS.
 */
export function simulate(s: Scenario, startMonth: number, { detail = true, months = monthsOf(s) } = {}): Simulation {
  const m = monthlyRate(s)
  const inflation = (1 + s.ipca / 100) ** (1 / 12)
  const lots: Lot[] = []
  if (s.initial > 0) {
    lots.push({ principal: s.initialCost ?? s.initial, value: s.initial, base: s.initial, paid: 0, born: -(s.initialAgeMonths ?? 0) })
  }
  let contributed = s.initial
  const row = (month: number, taxed: boolean): MonthRow => {
    const value = lots.reduce((sum, l) => sum + l.value, 0)
    const paid = lots.reduce((sum, l) => sum + l.paid, 0)
    const remaining = taxed ? taxDue(lots, month, s.tax) : 0
    const net = value - remaining
    return { month, contributed, gross: value + paid, tax: paid + remaining, net, netReal: net / inflation ** month }
  }
  const rows: MonthRow[] = [row(0, true)]
  let interestBeatsContribution: number | null = null
  for (let k = 1; k <= months; k++) {
    const calendar = ((startMonth - 1 + k - 1) % 12) + 1
    const regular = s.contribution * (1 + s.raise / 100) ** Math.floor((k - 1) / 12)
    const amount = regular + (calendar === s.extraMonth ? s.extraAmount : 0)
    const before = rows[rows.length - 1].gross
    const add = (born: number) => {
      if (amount <= 0) return
      lots.push({ principal: amount, value: amount, base: amount, paid: 0, born })
      contributed += amount
    }
    if (s.contributionAt === 'start') add(k - 1)
    for (const lot of lots) lot.value *= 1 + m
    if (s.contributionAt === 'end') add(k)
    if (s.tax === 'fund' && (calendar === 5 || calendar === 11)) {
      for (const lot of lots) {
        const cut = Math.max(0, lot.value - lot.base) * 0.15
        lot.value -= cut
        lot.paid += cut
        lot.base = lot.value
      }
    }
    const current = row(k, detail || k === months)
    rows.push(current)
    if (interestBeatsContribution === null && regular > 0 && current.gross - before - amount > regular) interestBeatsContribution = k
  }
  const final = rows[rows.length - 1]
  const target = (r: MonthRow) => (s.goalReal ? r.netReal : r.net)
  const goalReached = detail && s.goal > 0 ? (rows.find((r) => target(r) >= s.goal)?.month ?? null) : null

  // CA-9: the withdrawal phase earns the monthly rate less 15% tax (none when exempt).
  const net = s.tax === 'exempt' ? m : m * 0.85
  let withdrawalMonths: number | null = null
  if (detail && s.withdrawal > 0) {
    let balance = final.net
    for (let k = 1; k <= MAX_MONTHS; k++) {
      balance = balance * (1 + net) - s.withdrawal
      if (balance < 0) {
        withdrawalMonths = k - 1
        break
      }
    }
  }
  return {
    rows,
    final,
    interestBeatsContribution,
    goalReached,
    withdrawalMonths,
    perpetualWithdrawal: Math.max(0, final.net * ((1 + net) / inflation - 1)),
  }
}

export interface Solution {
  /** The scenario with the solved field filled in. */
  scenario: Scenario
  simulation: Simulation
  unreachable: boolean
  /** CA-5: for an exempt scenario, the pre-fixed % a year that reaches the same net with the regressive table. */
  equivalentTaxedRate: number | null
}

type Field = 'contribution' | 'initial' | 'rate'

/** Smallest value of `field` that reaches `goal`, by bisection (the net grows with each of them). */
function bisect(s: Scenario, field: Field, hasReached: (x: Scenario) => boolean): number | null {
  const at = (x: number): Scenario => ({ ...s, [field]: x, ...(field === 'initial' ? { initialCost: undefined } : {}) })
  if (hasReached(at(0))) return 0
  let hi = field === 'rate' ? 100 : Math.max(s.goal, 1)
  while (!hasReached(at(hi))) {
    hi *= 2
    if (hi > 1e12) return null
  }
  let lo = 0
  for (let i = 0; i < 100 && hi - lo > 1e-9 * Math.max(1, hi); i++) {
    const mid = (lo + hi) / 2
    if (hasReached(at(mid))) hi = mid
    else lo = mid
  }
  return hi
}

export function solve(s: Scenario, startMonth: number): Solution {
  const reached = (x: Scenario) => {
    const f = simulate(x, startMonth, { detail: false }).final
    return (x.goalReal ? f.netReal : f.net) >= x.goal
  }
  let scenario = s
  let unreachable = false
  if (s.solveFor === 'months') {
    const long = simulate(s, startMonth, { months: MAX_MONTHS })
    if (long.goalReached === null) unreachable = true
    else scenario = { ...s, term: long.goalReached, termUnit: 'months' }
  } else if (s.solveFor !== 'final') {
    const value = bisect(s, s.solveFor, reached)
    if (value === null) unreachable = true
    else scenario = { ...s, [s.solveFor]: value, ...(s.solveFor === 'initial' ? { initialCost: undefined } : {}) }
  }
  const simulation = simulate(scenario, startMonth)

  let equivalentTaxedRate: number | null = null
  if (!unreachable && scenario.tax === 'exempt' && monthsOf(scenario) > 0) {
    const taxed: Scenario = { ...scenario, tax: 'regressive', rateKind: 'pre', ratePeriod: 'year', goal: simulation.final.net, goalReal: false }
    equivalentTaxedRate = bisect(taxed, 'rate', reached)
  }
  return { scenario, simulation, unreachable, equivalentTaxedRate }
}

/** What an open fixed-income application fills in ("Simular uma aplicação"); null for an index we can't project. */
export function fromApplication(
  p: Pick<PositionDto, 'currentValue' | 'investedAmount' | 'costBasis' | 'appliedOn' | 'maturityOn' | 'index' | 'indexPercent' | 'spreadRate'>,
  today: string,
): Partial<Scenario> | null {
  const spread = p.spreadRate ?? 0
  const rate: Partial<Scenario> | null =
    p.index === 'cdi' ? (p.indexPercent ? { rateKind: 'cdi', rate: p.indexPercent } : { rateKind: 'cdi-plus', rate: spread })
    : p.index === 'selic' ? { rateKind: 'selic-plus', rate: spread }
    : p.index === 'ipca' ? { rateKind: 'ipca-plus', rate: spread }
    : p.index === 'pre' ? { rateKind: 'pre', ratePeriod: 'year', rate: spread }
    : null
  if (!rate) return null
  return {
    ...rate,
    solveFor: 'final',
    initial: p.currentValue,
    initialCost: p.investedAmount ?? p.costBasis,
    initialAgeMonths: p.appliedOn ? Math.max(0, dayjs(today).diff(p.appliedOn, 'month')) : 0,
    contribution: 0,
    extraMonth: null,
    extraAmount: 0,
    term: p.maturityOn ? Math.max(0, Math.ceil(dayjs(p.maturityOn).diff(today, 'month', true))) : 12,
    termUnit: 'months',
  }
}
