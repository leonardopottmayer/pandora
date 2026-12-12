/**
 * The icon packs the web draws: Lucide's general icons (stroked), a few hundred Simple Icons technology logos (filled,
 * with their brand color), the cloud vendors' architecture icons and Twemoji's emoji (whole colored pictures), each one JSON chunk loaded
 * the first time an icon of it is drawn or the icons panel needs it. Names are the pack's key and the icon's, as the
 * backend's packs list them: `lucide.cloud`, `simple-icons.github`, `aws.amazon-s3`.
 */
export type IconSet = 'lucide' | 'simple-icons' | PictureSet
export type CloudSet = 'aws' | 'azure' | 'gcp' | 'kubernetes'
/** The sets drawn as whole pictures: the cloud vendors' and the emoji (the panel's stickers). */
export type PictureSet = CloudSet | 'emoji'

type Lucide = Record<string, string>
/** A logo: its path, its brand color without `#`, its title. */
type Simple = Record<string, [string, string, string]>
/** A picture icon (cloud or emoji): its title and its SVG document. */
type Cloud = Record<string, [string, string]>

const importers: Record<IconSet, () => Promise<{ default: unknown }>> = {
  lucide: () => import('../icons/lucide.json'),
  'simple-icons': () => import('../icons/simple.json'),
  aws: () => import('../icons/aws.json'),
  azure: () => import('../icons/azure.json'),
  gcp: () => import('../icons/gcp.json'),
  kubernetes: () => import('../icons/kubernetes.json'),
  emoji: () => import('../icons/emoji.json'),
}

const loaded: { lucide?: Lucide; 'simple-icons'?: Simple } & Partial<Record<PictureSet, Cloud>> = {}
const pending = new Map<IconSet, Promise<void>>()
const failed = new Set<IconSet>()
const listeners = new Set<() => void>()

export const ICON_SETS: IconSet[] = ['lucide', 'simple-icons']
export const CLOUD_SETS: CloudSet[] = ['aws', 'azure', 'gcp', 'kubernetes']

/** The set an icon name belongs to; null when it names none. */
export function setOf(icon: unknown): IconSet | null {
  if (typeof icon !== 'string') return null
  const set = icon.slice(0, icon.indexOf('.')) as IconSet
  return set === 'lucide' || set === 'simple-icons' || isPicture(set) ? set : null
}

export const isCloud = (set: unknown): set is CloudSet => CLOUD_SETS.includes(set as CloudSet)
export const isPicture = (set: unknown): set is PictureSet => set === 'emoji' || isCloud(set)

const nameOf = (icon: string): string => icon.slice(icon.indexOf('.') + 1)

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

/** A cloud icon: a whole colored picture, as an SVG document in a `data:` URL. */
export interface IconPicture {
  url: string
}

const urls = new Map<string, string>()
const images = new Map<string, HTMLImageElement>()

/** A cloud icon's picture decoded for drawing; null until it has (listeners hear when it does). */
export function iconImage(url: string): HTMLImageElement | null {
  let image = images.get(url)
  if (!image) {
    image = new Image()
    image.onload = () => listeners.forEach((listener) => listener())
    image.src = url
    images.set(url, image)
  }
  return image.complete && image.naturalWidth > 0 ? image : null
}

/**
 * The icon's path or picture; `loading` while its set is on the way (asking starts it), `missing` when the set failed
 * or has no such name (a set version that dropped it: the item draws a placeholder and is kept).
 */
export function iconPath(icon: unknown): IconPath | IconPicture | 'loading' | 'missing' {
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
  if (isPicture(set)) {
    let url = urls.get(icon as string)
    if (!url) urls.set(icon as string, (url = `data:image/svg+xml;charset=utf-8,${encodeURIComponent((entry as Cloud[string])[1])}`))
    return { url }
  }
  return set === 'simple-icons' ? { d: (entry as Simple[string])[0], logo: true } : { d: entry as string, logo: false }
}

/** A logo's brand color as `#rrggbb`; undefined for a general icon or before its set loaded. */
export function brandColor(icon: string): string | undefined {
  const entry = setOf(icon) === 'simple-icons' ? loaded['simple-icons']?.[nameOf(icon)] : undefined
  return entry && `#${entry[1]}`
}

/** A `#rrggbb` color's relative luminance (WCAG), 0 to 1; NaN for anything else. */
function luminance(color: string): number {
  const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(color)
  if (!m) return NaN
  const [r, g, b] = m.slice(1).map((x) => {
    const c = parseInt(x, 16) / 255
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

/**
 * A logo's color as it reads on `background`: one too close to it (black logos on a dark board, white ones on a light
 * one) gives way to `ink`. A color that is not `#rrggbb` is kept.
 */
export function readableOn(color: string, background: string, ink: string): string {
  const [a, b] = [luminance(color), luminance(background)]
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05) < 1.6 ? ink : color
}

/** What the icons panel lists: the icon's name and how it reads. */
export interface IconEntry {
  icon: string
  title: string
}

/**
 * How the panel groups them: logos in groups made by hand, general icons in Lucide's own categories (an icon can sit in
 * several), and Lucide's search words. Built with the sets from the same package versions; see icons/LICENSES.md.
 */
export interface IconCatalog {
  logos: Record<string, string[]>
  icons: Record<string, string[]>
  tags: Record<string, string[]>
  /** The cloud icons by vendor and category (`AWS · Compute`), as full names. */
  cloud: Record<string, string[]>
  /** The emoji codes by category (`smileys_people`), and each one's search words in English and Portuguese. */
  emoji: Record<string, string[]>
  emojiWords: Record<string, string>
}

let catalog: IconCatalog | null = null

/** Loads both sets and the catalog once. */
export async function loadIconCatalog(): Promise<IconCatalog> {
  const [module] = await Promise.all([import('../icons/catalog.json'), ...ICON_SETS.map(loadIconSet)])
  catalog = module.default as IconCatalog
  return catalog
}

const logoEntry = (slug: string): IconEntry => ({ icon: `simple-icons.${slug}`, title: loaded['simple-icons']?.[slug]?.[2] ?? slug })
const iconEntry = (name: string): IconEntry => ({ icon: `lucide.${name}`, title: name.replace(/-/g, ' ') })
const cloudEntry = (icon: string): IconEntry => ({ icon, title: (loaded[setOf(icon) as PictureSet]?.[nameOf(icon)]?.[0]) ?? nameOf(icon) })

/** A group's logos, a category's icons, a cloud group's icons or a category's emoji, as the panel lists them. */
export function groupIcons(kind: 'logos' | 'icons' | 'cloud' | 'emoji', key: string): IconEntry[] {
  if (kind === 'cloud') return (catalog?.cloud[key] ?? []).map(cloudEntry)
  if (kind === 'emoji') return (catalog?.emoji[key] ?? []).map((code) => cloudEntry(`emoji.${code}`))
  return (catalog?.[kind][key] ?? []).map(kind === 'logos' ? logoEntry : iconEntry).sort((a, b) => a.title.localeCompare(b.title))
}

/** Loads the cloud sets (the panel's cloud tab). */
export const loadCloudSets = (): Promise<void[]> => Promise.all(CLOUD_SETS.map(loadIconSet))

/** The emoji whose English or Portuguese words have the term (the stickers tab's search). */
export function searchEmoji(term: string, limit = 120): IconEntry[] {
  const t = term.trim().toLowerCase()
  const out: IconEntry[] = []
  for (const [code, words] of Object.entries(catalog?.emojiWords ?? {})) {
    if (out.length >= limit) break
    if (words.includes(t)) out.push(cloudEntry(`emoji.${code}`))
  }
  return out
}

/** The loaded sets' icons whose name, title or search words have the term, logos first. */
export function searchIcons(term: string, limit = 120): IconEntry[] {
  const t = term.trim().toLowerCase()
  const out: IconEntry[] = []
  for (const [slug, [, , title]] of Object.entries(loaded['simple-icons'] ?? {})) {
    if (out.length >= limit) break
    if (!t || slug.includes(t) || title.toLowerCase().includes(t)) out.push(logoEntry(slug))
  }
  for (const name of Object.keys(loaded.lucide ?? {})) {
    if (out.length >= limit) break
    if (!t || name.includes(t) || catalog?.tags[name]?.some((tag) => tag.includes(t))) out.push(iconEntry(name))
  }
  // The cloud sets once the cloud tab loaded them.
  for (const set of CLOUD_SETS) {
    for (const [slug, [title]] of Object.entries(loaded[set] ?? {})) {
      if (out.length >= limit) return out
      if (!t || slug.includes(t) || title.toLowerCase().includes(t)) out.push({ icon: `${set}.${slug}`, title })
    }
  }
  return out
}

/** For tests: puts a set in place without loading its chunk. */
export function provideIconSet(set: IconSet, data: Lucide | Simple | Cloud): void {
  ;(loaded as Record<IconSet, unknown>)[set] = data
  pending.set(set, Promise.resolve())
  failed.delete(set)
}
