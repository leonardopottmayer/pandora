/** A decimal or long as the backend writes it (Tars spec/json.md): `"149.90"`, `"-3"`, `"9007199254740993"`. */
const DECIMAL = /^-?(0|[1-9][0-9]*)(\.[0-9]+)?$/

/**
 * Turns the decimal and long fields named in `fields` back into numbers, at any depth of `data`.
 * The backend writes them as strings so no digit is lost; the screens do arithmetic with them.
 * Only a valid decimal string under one of those names changes, so a text field is left alone.
 */
export function withNumbers<T>(data: T, fields: ReadonlySet<string>): T {
  if (Array.isArray(data)) return data.map((item) => withNumbers(item, fields)) as T
  if (data === null || typeof data !== 'object') return data
  const out: Record<string, unknown> = {}
  for (const [key, value] of Object.entries(data)) {
    out[key] = fields.has(key) ? toNumbers(value) : withNumbers(value, fields)
  }
  return out as T
}

/** A named field: a decimal string, or a list of them (a series), becomes numbers. */
function toNumbers(value: unknown): unknown {
  if (typeof value === 'string' && DECIMAL.test(value)) return Number(value)
  if (Array.isArray(value)) return value.map(toNumbers)
  if (value !== null && typeof value === 'object')
    return Object.fromEntries(Object.entries(value).map(([k, v]) => [k, toNumbers(v)]))
  return value
}
