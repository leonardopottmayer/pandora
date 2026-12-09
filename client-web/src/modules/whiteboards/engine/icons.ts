/**
 * The icon sets (W4 D2, D3): Lucide's general icons (stroked) and a few hundred Simple Icons technology logos (filled,
 * with their brand color), each one JSON chunk loaded the first time an icon of it is drawn or the icons section
 * opens. Names are `lucide:<name>` and `simple:<slug>`.
 */
export type IconSet = 'lucide' | 'simple'

type Lucide = Record<string, string>
/** A logo: its path, its brand color without `#`, its title. */
type Simple = Record<string, [string, string, string]>

const importers: Record<IconSet, () => Promise<{ default: unknown }>> = {
  lucide: () => import('../icons/lucide.json'),
  simple: () => import('../icons/simple.json'),
}

const loaded: { lucide?: Lucide; simple?: Simple } = {}
const pending = new Map<IconSet, Promise<void>>()
const failed = new Set<IconSet>()
const listeners = new Set<() => void>()

export const ICON_SETS: IconSet[] = ['lucide', 'simple']

/** The set an icon name belongs to; null when it names none. */
export function setOf(icon: unknown): IconSet | null {
  if (typeof icon !== 'string') return null
  const set = icon.slice(0, icon.indexOf(':'))
  return set === 'lucide' || set === 'simple' ? set : null
}

const nameOf = (icon: string): string => icon.slice(icon.indexOf(':') + 1)

/** Loads a set once; every listener hears when it arrives (or fails). */
export function loadIconSet(set: IconSet): Promise<void> {
  let promise = pending.get(set)
  if (!promise) {
    promise = importers[set]().then(
      (module) => {
        ;(loaded as Record<IconSet, unknown>)[set] = module.default
        listeners.forEach((listener) => listener())
      },
      () => {
        failed.add(set)
        listeners.forEach((listener) => listener())
      },
    )
    pending.set(set, promise)
  }
  return promise
}

/** Calls back whenever a set arrives; returns the unsubscribe. */
export function onIconSet(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export interface IconPath {
  /** SVG path data on a 24-unit square. */
  d: string
  /** A logo, filled; a general icon is stroked (width 2, round). */
  logo: boolean
}

/**
 * The icon's path; `loading` while its set is on the way (asking starts it), `missing` when the set failed or has no
 * such name (a set version that dropped it: the item draws a placeholder and is kept).
 */
export function iconPath(icon: unknown): IconPath | 'loading' | 'missing' {
  const set = setOf(icon)
  if (!set) return 'missing'
  if (failed.has(set)) return 'missing'
  const data = loaded[set]
  if (!data) {
    void loadIconSet(set)
    return 'loading'
  }
  const entry = data[nameOf(icon as string)]
  if (!entry) return 'missing'
  return set === 'simple' ? { d: (entry as Simple[string])[0], logo: true } : { d: entry as string, logo: false }
}

/** A logo's brand color as `#rrggbb`; undefined for a general icon or before its set loaded. */
export function brandColor(icon: string): string | undefined {
  const entry = setOf(icon) === 'simple' ? loaded.simple?.[nameOf(icon)] : undefined
  return entry && `#${entry[1]}`
}

/** What the icons section lists: the name, its words for the search and how it reads. */
export interface IconEntry {
  icon: string
  title: string
}

/** The loaded sets' icons whose name or title has the term, logos first when the term is a word they hold. */
export function searchIcons(term: string, limit = 120): IconEntry[] {
  const t = term.trim().toLowerCase()
  const out: IconEntry[] = []
  for (const [slug, [, , title]] of Object.entries(loaded.simple ?? {})) {
    if (out.length >= limit) break
    if (!t || slug.includes(t) || title.toLowerCase().includes(t)) out.push({ icon: `simple:${slug}`, title })
  }
  for (const name of Object.keys(loaded.lucide ?? {})) {
    if (out.length >= limit) break
    if (!t || name.includes(t)) out.push({ icon: `lucide:${name}`, title: name.replace(/-/g, ' ') })
  }
  return out
}

/** For tests: puts a set in place without loading its chunk. */
export function provideIconSet(set: IconSet, data: Lucide | Simple): void {
  ;(loaded as Record<IconSet, unknown>)[set] = data
  pending.set(set, Promise.resolve())
  failed.delete(set)
}
