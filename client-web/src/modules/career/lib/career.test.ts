import { describe, expect, it } from 'vitest'
import type { PositionDto, SalaryDto } from '../models'
import { byRecency, salaryHistory, splitMonths, unionMonths } from './career'

const today = '2026-12-19'

describe('unionMonths', () => {
  it('counts a year as twelve months and overlaps once', () => {
    expect(unionMonths([{ start: '2020-01-01', end: '2020-12-31' }], today)).toBe(12)
    expect(unionMonths([{ start: '2020-01-01', end: '2020-08-31' }, { start: '2020-06-01', end: '2020-12-31' }], today)).toBe(12)
  })

  it('joins back-to-back periods, leaves gaps out, runs an open end to today and ignores the future', () => {
    expect(unionMonths([{ start: '2020-01-01', end: '2020-03-31' }, { start: '2020-04-01', end: '2020-04-30' }, { start: '2021-01-01', end: '2021-02-28' }], today)).toBe(6)
    expect(unionMonths([{ start: '2025-12-20', end: null }], today)).toBe(12)
    expect(unionMonths([{ start: '2027-01-01', end: null }], today)).toBe(0)
    expect(unionMonths([], today)).toBe(0)
  })
})

it('splits months into years', () => expect(splitMonths(27)).toEqual({ years: 2, months: 3 }))

it('orders positions newest first, the current ones on top', () => {
  const p = (id: string, startDate: string, endDate: string | null) => ({ id, startDate, endDate }) as PositionDto
  expect([p('a', '2018-01-01', '2019-01-01'), p('b', '2022-01-01', null), p('c', '2019-02-01', '2021-12-31')].sort(byRecency).map((x) => x.id))
    .toEqual(['b', 'c', 'a'])
})

it('gives each salary its change from the previous one, only when comparable', () => {
  const s = (effectiveFrom: string, amount: number, currency = 'BRL', period = 'monthly') =>
    ({ id: effectiveFrom, positionId: 'p', effectiveFrom, amount, currency, period, benefits: null, note: null }) as SalaryDto
  const steps = salaryHistory([s('2023-01-01', 5500), s('2022-01-01', 5000), s('2024-01-01', 70000, 'BRL', 'yearly')])
  expect(steps.map((x) => x.effectiveFrom)).toEqual(['2022-01-01', '2023-01-01', '2024-01-01'])
  expect(steps.map((x) => x.change)).toEqual([null, 10, null])
})
