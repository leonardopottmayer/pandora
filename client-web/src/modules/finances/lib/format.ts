import i18n from '@/i18n'
import { amountsHidden } from '@/components/privacy'

/** Maps the app language to a BCP-47 locale for Intl. */
function currentLocale(): string {
  return i18n.language === 'en' ? 'en-US' : 'pt-BR'
}

/**
 * Formats a monetary amount using Intl.NumberFormat with the backend currency
 * (ISO 4217 or crypto ticker). Crypto tickers unknown to Intl fall back to
 * decimal + code format (e.g. "0.50000000 BTC").
 */
export function formatMoney(amount: number, currency: string): string {
  if (amountsHidden()) return maskedMoney(currency)
  const locale = currentLocale()
  try {
    return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(amount)
  } catch {
    const digits = new Intl.NumberFormat(locale, {
      minimumFractionDigits: 2,
      maximumFractionDigits: 8,
    }).format(amount)
    return `${digits} ${currency}`
  }
}

/** The currency's symbol and a mask, for privacy mode ("R$ ••••"). */
function maskedMoney(currency: string): string {
  try {
    const symbol = new Intl.NumberFormat(currentLocale(), { style: 'currency', currency }).formatToParts(0).find((p) => p.type === 'currency')
    return `${symbol?.value ?? currency} ••••`
  } catch {
    return `•••• ${currency}`
  }
}

/** Formats a `DateOnly` date ("yyyy-MM-dd") in the current locale without timezone drift. */
export function formatDate(isoDate: string | null | undefined): string {
  if (!isoDate) return ''
  const [year, month, day] = isoDate.split('-').map(Number)
  if (!year || !month || !day) return isoDate
  return new Intl.DateTimeFormat(currentLocale()).format(new Date(year, month - 1, day))
}

/** A `DateOnly` date as a day heading, with the weekday ("Fri, Jun 13"). */
export function formatDay(isoDate: string): string {
  const [year, month, day] = isoDate.split('-').map(Number)
  if (!year || !month || !day) return isoDate
  return new Intl.DateTimeFormat(currentLocale(), { weekday: 'short', day: 'numeric', month: 'short' }).format(
    new Date(year, month - 1, day),
  )
}

/** Formats a `DateTimeOffset` (ISO 8601) as date+time in the current locale. */
/** An instant as date + time on the account zone's clock (the Identity preference), not the device's. */
export function formatDateTime(iso: string | null | undefined, timeZone: string): string {
  if (!iso) return ''
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return iso
  return new Intl.DateTimeFormat(currentLocale(), { dateStyle: 'short', timeStyle: 'short', timeZone }).format(d)
}

/** Formats a statement reference month ("yyyy-MM" or "yyyy-MM-dd") as month/year. */
export function formatReferenceMonth(reference: string | null | undefined): string {
  if (!reference) return ''
  const [year, month] = reference.split('-').map(Number)
  if (!year || !month) return reference
  return new Intl.DateTimeFormat(currentLocale(), { month: 'short', year: 'numeric' }).format(
    new Date(year, month - 1, 1),
  )
}

/** A month for a chart's axis, short enough to sit level ("jan/26"). */
export function formatMonthShort(reference: string): string {
  const [year, month] = reference.split('-').map(Number)
  if (!year || !month) return reference
  const name = new Intl.DateTimeFormat(currentLocale(), { month: 'short' }).format(new Date(year, month - 1, 1))
  return `${name.replace('.', '')}/${String(year).slice(2)}`
}

/** A short amount for a chart's axis ("R$ 1,2 mil"); the tooltip shows the full one. */
export function formatMoneyCompact(amount: number, currency: string): string {
  if (amountsHidden()) return maskedMoney(currency)
  try {
    return new Intl.NumberFormat(currentLocale(), { style: 'currency', currency, notation: 'compact' }).format(amount)
  } catch {
    return `${new Intl.NumberFormat(currentLocale(), { notation: 'compact' }).format(amount)} ${currency}`
  }
}

/** Formats a ratio as a signed percentage ("+1,25%", "−0,4%"), for gains. */
export function formatSignedPercent(ratio: number): string {
  return new Intl.NumberFormat(currentLocale(), { style: 'percent', maximumFractionDigits: 2, signDisplay: 'exceptZero' }).format(ratio)
}
