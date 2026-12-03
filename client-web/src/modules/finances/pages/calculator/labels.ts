import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import type { MonthRow } from '../../lib/calculator'
import { formatMonthShort } from '../../lib/format'

export function usePeriodLabels(start: Dayjs) {
  const { t, i18n } = useTranslation()
  const pct = (v: number) => `${new Intl.NumberFormat(i18n.language === 'en' ? 'en-US' : 'pt-BR', { maximumFractionDigits: 2 }).format(v)}%`
  /** "7 anos e 3 meses". */
  const duration = (months: number) => {
    const y = Math.floor(months / 12)
    const m = months % 12
    const parts = [y && t('finances.calculator.yearsCount', { count: y }), (m || !y) && t('finances.calculator.monthsCount', { count: m })]
    return parts.filter(Boolean).join(t('finances.calculator.and'))
  }
  /** Month k of the simulation as a calendar month ("out/29"); month 1 is the current one. */
  const calendar = (k: number) => formatMonthShort(start.add(Math.max(k - 1, 0), 'month').format('YYYY-MM'))
  return { pct, duration, calendar }
}

/** One row per year, plus the last month when the term isn't whole years. */
export function yearly(rows: MonthRow[]) {
  return rows.filter((r) => r.month > 0 && (r.month % 12 === 0 || r.month === rows.length - 1))
}
