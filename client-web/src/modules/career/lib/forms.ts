import dayjs, { type Dayjs } from 'dayjs'

/** A `DateOnly` ("yyyy-MM-dd") for the API, from a picker's value. */
export const toApiDate = (d: Dayjs | null | undefined): string | null => (d ? d.format('YYYY-MM-DD') : null)
/** A picker's value from a `DateOnly`. */
export const fromApiDate = (s: string | null | undefined): Dayjs | undefined => (s ? dayjs(s) : undefined)
/** A form's text field as the API wants it: blank is null. */
export const optional = (s: string | null | undefined): string | null => (s?.trim() ? s.trim() : null)

/** The end can't come before the start; checked here so the user sees it under the field. */
export function endAfterStart(startField: string, message: string) {
  return ({ getFieldValue }: { getFieldValue: (name: string) => unknown }) => ({
    validator: (_: unknown, end: Dayjs | null) => {
      const start = getFieldValue(startField) as Dayjs | null
      return !end || !start || !end.isBefore(start, 'day') ? Promise.resolve() : Promise.reject(new Error(message))
    },
  })
}
