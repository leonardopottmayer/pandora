import { describe, expect, it } from 'vitest'
import dayjs from 'dayjs'
import type { GoalDto, GoalEntryDto } from '../models'
import { aggregate, countsOn, currentProgress, evaluate, history, periodRange, projection, statusOf, streak, streaks, targetOn } from './goals'

const d = (s: string) => dayjs(s)
const fmt = (r: { start: dayjs.Dayjs; end: dayjs.Dayjs }) => [r.start.format('YYYY-MM-DD'), r.end.format('YYYY-MM-DD')]

function goal(over: Partial<GoalDto> = {}): GoalDto {
  return {
    id: 'g', name: 'Água', kind: 'quantity', shape: 'recurring', rule: 'at-least', period: 'day', unit: 'L', color: null,
    icon: null, weekdays: 127, pace: true, display: 'ring', startsOn: '2026-11-01', deadline: null, archivedAt: null,
    targets: [{ startsOn: '2026-11-01', target: 3, targetMax: null }], source: 'manual', sourceRef: null, currency: null,
    sourceStatus: 'ok', reminderTimes: [], quickValues: [], ...over,
  }
}

let seq = 0
function entry(occurredOn: string, value = 1, occurredAt: string | null = null): GoalEntryDto {
  seq++
  return { id: `e${seq}`, goalId: 'g', occurredOn, occurredAt, value, note: null, createdAt: `2026-01-01T00:00:${String(seq % 60).padStart(2, '0')}Z` }
}

describe('periodRange', () => {
  // 2026-12-03 is a Thursday.
  it('starts the week on the user preference', () => {
    expect(fmt(periodRange('week', d('2026-12-03'), 'sunday'))).toEqual(['2026-11-29', '2026-12-05'])
    expect(fmt(periodRange('week', d('2026-12-03'), 'monday'))).toEqual(['2026-11-30', '2026-12-06'])
    expect(fmt(periodRange('week', d('2026-11-29'), 'monday'))).toEqual(['2026-11-23', '2026-11-29'])
  })

  it('covers month, quarter and year', () => {
    expect(fmt(periodRange('month', d('2026-02-10'), 'sunday'))).toEqual(['2026-02-01', '2026-02-28'])
    expect(fmt(periodRange('quarter', d('2026-12-03'), 'sunday'))).toEqual(['2026-10-01', '2026-12-31'])
    expect(fmt(periodRange('year', d('2026-12-03'), 'sunday'))).toEqual(['2026-01-01', '2026-12-31'])
  })
})

describe('countsOn (GO-5)', () => {
  it('skips the weekend of a Monday-to-Friday daily goal', () => {
    const g = goal({ weekdays: 31 })
    expect(countsOn(g, d('2026-12-04'))).toBe(true) // Friday
    expect(countsOn(g, d('2026-12-05'))).toBe(false) // Saturday
    expect(countsOn(goal({ period: 'week', weekdays: 31 }), d('2026-12-05'))).toBe(true)
  })
})

describe('targetOn (GO-4)', () => {
  const g = goal({ targets: [{ startsOn: '2026-11-01', target: 3, targetMax: null }, { startsOn: '2026-12-01', target: 2, targetMax: null }] })
  it('takes the period in force, or the first before all of them', () => {
    expect(targetOn(g, '2026-11-30').target).toBe(3)
    expect(targetOn(g, '2026-12-01').target).toBe(2)
    expect(targetOn(g, '2026-10-01').target).toBe(3)
  })
})

describe('aggregate', () => {
  const es = [entry('2026-12-01', 2), entry('2026-12-01', 4, '07:00'), entry('2026-12-02', 3)]
  it('sums, counts days, takes the last value or averages', () => {
    expect(aggregate('quantity', es)).toBe(9)
    expect(aggregate('check', es)).toBe(2)
    expect(aggregate('value', es)).toBe(3)
    expect(aggregate('scale', es)).toBe(3)
    expect(aggregate('value', [])).toBeNull()
    expect(aggregate('duration', [])).toBe(0)
  })
})

describe('statusOf (GO-7)', () => {
  const t = { startsOn: '', target: 10, targetMax: null }
  it('at-least', () => {
    expect(statusOf('at-least', 10, t, 5)).toBe('met')
    expect(statusOf('at-least', 6, t, 5)).toBe('on-pace')
    expect(statusOf('at-least', 4, t, 5)).toBe('behind')
    expect(statusOf('at-least', 4, t, null)).toBe('open')
  })
  it('at-most', () => {
    expect(statusOf('at-most', 11, t, 5)).toBe('over')
    expect(statusOf('at-most', 8, t, 5)).toBe('near')
    expect(statusOf('at-most', 6, t, 5)).toBe('above-pace')
    expect(statusOf('at-most', 4, t, 5)).toBe('within')
  })
  it('between, nothing logged and a day off', () => {
    const range = { startsOn: '', target: 3, targetMax: 4 }
    expect(statusOf('between', 5, range, null)).toBe('above-range')
    expect(statusOf('between', 3.5, range, null)).toBe('in-range')
    expect(statusOf('between', 2, range, null)).toBe('below-range')
    expect(statusOf('at-least', null, t, null)).toBe('empty')
    expect(statusOf('at-least', 0, t, null, false)).toBe('rest')
  })
})

describe('currentProgress (GO-6)', () => {
  it('paces a weekly sum by the days elapsed', () => {
    const g = goal({ period: 'week', kind: 'duration', targets: [{ startsOn: '2026-11-01', target: 700, targetMax: null }] })
    // Week of 2026-11-29 (Sunday) to 12-05; Thursday is day 5 of 7.
    const p = currentProgress(g, [entry('2026-11-30', 300), entry('2026-11-28', 999)], d('2026-12-03'), 'sunday')
    expect(p.value).toBe(300)
    expect(p.expected).toBe(500)
    expect(p.status).toBe('behind')
  })
  it('has no pace on a daily goal', () => {
    expect(currentProgress(goal(), [entry('2026-12-03', 1)], d('2026-12-03'), 'sunday').status).toBe('open')
  })
})

describe('streak (GO-8)', () => {
  it('counts back from yesterday and adds today once met', () => {
    const es = [entry('2026-12-01', 3), entry('2026-12-02', 3)]
    expect(streak(goal(), es, d('2026-12-03'), 'sunday')).toBe(2)
    expect(streak(goal(), [...es, entry('2026-12-03', 3)], d('2026-12-03'), 'sunday')).toBe(3)
    expect(streak(goal(), [entry('2026-12-01', 3)], d('2026-12-03'), 'sunday')).toBe(0)
  })
  it('skips days that do not count and stops at the start', () => {
    // Weekdays only: Fri 12-04 met, Sat/Sun off, Mon 12-07 met; today Tue 12-08.
    const g = goal({ weekdays: 31, startsOn: '2026-12-04' })
    expect(streak(g, [entry('2026-12-04', 3), entry('2026-12-07', 3)], d('2026-12-08'), 'sunday')).toBe(2)
  })
  it('keeps the longest run as the best', () => {
    // Met 11-25..11-27 (3), missed 11-28, met 11-29..12-01 and 12-02 (4), today open.
    const met = ['2026-11-25', '2026-11-26', '2026-11-27', '2026-11-29', '2026-11-30', '2026-12-01', '2026-12-02']
    expect(streaks(goal(), met.map((day) => entry(day, 3)), d('2026-12-03'), 'sunday')).toEqual({ current: 4, best: 4 })
    expect(streaks(goal(), met.slice(0, 5).map((day) => entry(day, 3)), d('2026-12-03'), 'sunday')).toEqual({ current: 0, best: 3 })
  })
  it('does not count the current period of an at-most goal', () => {
    const g = goal({ rule: 'at-most', startsOn: '2026-12-02' })
    expect(streak(g, [], d('2026-12-03'), 'sunday')).toBe(1)
  })
})

describe('history', () => {
  it('stops at the goal start, oldest first', () => {
    const h = history(goal({ startsOn: '2026-12-02' }), [entry('2026-12-02', 3)], d('2026-12-03'), 'sunday', 10)
    expect(h.map((p) => [p.range.start.format('YYYY-MM-DD'), p.met])).toEqual([['2026-12-02', true], ['2026-12-03', false]])
  })
})

describe('projection (GO-9)', () => {
  const weight = goal({
    kind: 'value', shape: 'deadline', rule: 'reach', period: null, startsOn: '2026-11-01', deadline: '2027-06-01',
    targets: [{ startsOn: '2026-11-01', target: 78, targetMax: null }],
  })

  it('needs two days logged for a trend', () => {
    expect(projection(weight, [entry('2026-11-01', 85)], d('2026-12-03')).status).toBe('no-trend')
  })
  it('projects a value going down', () => {
    // 1 kg every 10 days from 85: 78 at day 70 → 2027-01-10.
    const p = projection(weight, [entry('2026-11-01', 85), entry('2026-11-11', 84), entry('2026-11-21', 83)], d('2026-12-03'))
    expect(p.status).toBe('on-pace')
    expect(p.projectedOn?.format('YYYY-MM-DD')).toBe('2027-01-10')
    expect(p.perMonth).toBeLessThan(0)
  })
  it('is behind when the trend goes the wrong way, reached when there', () => {
    expect(projection(weight, [entry('2026-11-01', 85), entry('2026-11-11', 86)], d('2026-12-03')).status).toBe('behind')
    expect(projection(weight, [entry('2026-11-01', 85), entry('2026-11-11', 77)], d('2026-12-03')).status).toBe('reached')
  })
  it('runs a total for the sums from zero', () => {
    const books = goal({ ...weight, kind: 'quantity', targets: [{ startsOn: '2026-11-01', target: 24, targetMax: null }] })
    const p = projection(books, [entry('2026-11-11', 1), entry('2026-11-21', 1)], d('2026-12-03'))
    expect(p.current).toBe(2)
    expect(p.points.map((x) => x.value)).toEqual([1, 2])
    expect(p.status).toBe('behind')
    expect(projection(books, [entry('2026-11-11', 1), entry('2026-11-21', 1)], d('2027-07-01')).status).toBe('passed')
  })
})

describe('goals with a source (G2)', () => {
  const budget = goal({
    rule: 'at-most', period: 'month', source: 'budget', sourceRef: 'c', currency: 'BRL', unit: null,
    targets: [{ startsOn: '2026-10-01', target: 600, targetMax: null }, { startsOn: '2026-12-01', target: 0, targetMax: null }],
  })

  it('a month without a budget is not judged and breaks no streak (GO-11)', () => {
    const state = evaluate(budget, [entry('2026-12-02', 50)], d('2026-12-03'), 'monday')
    expect(state.status).toBe('no-budget')
    expect(countsOn(budget, d('2026-12-01'))).toBe(false)
    expect(countsOn(budget, d('2026-11-01'))).toBe(true)
    expect(countsOn(budget, d('2026-09-01'))).toBe(false) // before the first budget
  })

  it('the history of a goal with a source starts where its numbers do', () => {
    const fresh = { ...budget, startsOn: '2026-12-03' }
    const months = history(fresh, [entry('2026-09-10', 900), entry('2026-10-10', 700), entry('2026-11-05', 100)], d('2026-12-03'), 'monday', 4)
    expect(months.map((m) => [m.range.start.format('YYYY-MM'), m.value, m.met, m.counts])).toEqual([
      ['2026-09', 900, false, false], ['2026-10', 700, false, true], ['2026-11', 100, true, true], ['2026-12', 0, true, false],
    ])
  })

  it('a source that cannot be read has nothing to judge (GO-14)', () => {
    const state = evaluate(goal({ source: 'contributions', currency: 'BRL', sourceStatus: 'unavailable' }), [], d('2026-12-03'), 'monday')
    expect(state).toMatchObject({ status: 'unavailable', tone: 'neutral', progress: null, projection: null })
  })
})
