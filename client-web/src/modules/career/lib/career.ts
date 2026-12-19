import dayjs from 'dayjs'
import type { TFunction } from 'i18next'
import type { PositionDto, SalaryDto } from '../models'

const DAYS_PER_MONTH = 365.25 / 12

/**
 * Months covered by the union of the periods, overlaps counted once and an open end running to today —
 * the rule the backend uses for technology time (TechnologyTime.Months), here for total experience.
 */
export function unionMonths(periods: { start: string; end: string | null }[], today: string): number {
  const ranges = periods
    .map((p) => ({ start: dayjs(p.start), end: dayjs(p.end ?? today).isAfter(today) ? dayjs(today) : dayjs(p.end ?? today) }))
    .filter((r) => !r.start.isAfter(r.end))
    .sort((a, b) => a.start.valueOf() - b.start.valueOf())
  let days = 0
  let current: { start: dayjs.Dayjs; end: dayjs.Dayjs } | null = null
  for (const r of ranges) {
    if (current && !r.start.isAfter(current.end.add(1, 'day'))) {
      if (r.end.isAfter(current.end)) current.end = r.end
      continue
    }
    if (current) days += current.end.diff(current.start, 'day') + 1
    current = { ...r }
  }
  if (current) days += current.end.diff(current.start, 'day') + 1
  return Math.round(days / DAYS_PER_MONTH)
}

/** A count of months as years and the months left over. */
export function splitMonths(months: number): { years: number; months: number } {
  return { years: Math.floor(months / 12), months: months % 12 }
}

/** The positions held now (no end date). */
export function currentPositions(positions: PositionDto[]): PositionDto[] {
  return positions.filter((p) => !p.endDate)
}

/** Newest first: the current ones by start, then the rest by end. */
export function byRecency(a: PositionDto, b: PositionDto): number {
  const end = (p: PositionDto) => p.endDate ?? '9999-12-31'
  return end(b).localeCompare(end(a)) || b.startDate.localeCompare(a.startDate)
}

export interface SalaryStep extends SalaryDto {
  /** The change from the previous value, in percent; null for the first or when currency or period changed. */
  change: number | null
}

/** A position's salary history, oldest first, each value with its change from the one before. */
export function salaryHistory(salaries: SalaryDto[]): SalaryStep[] {
  const sorted = [...salaries].sort((a, b) => a.effectiveFrom.localeCompare(b.effectiveFrom))
  return sorted.map((s, i) => {
    const prev = sorted[i - 1]
    const comparable = prev && prev.currency === s.currency && prev.period === s.period && prev.amount > 0
    return { ...s, change: comparable ? ((s.amount - prev.amount) / prev.amount) * 100 : null }
  })
}

/** "2 years and 3 months", "8 months", or "less than a month". */
export function formatDuration(months: number, t: TFunction): string {
  const split = splitMonths(months)
  if (split.years && split.months)
    return t('career.duration.both', { years: t('career.duration.years', { count: split.years }), months: t('career.duration.months', { count: split.months }) })
  if (split.years) return t('career.duration.years', { count: split.years })
  if (split.months) return t('career.duration.months', { count: split.months })
  return t('career.duration.none')
}
