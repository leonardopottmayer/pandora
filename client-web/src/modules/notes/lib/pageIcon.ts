// The icon of a page, space or folder, stored as text (icon VARCHAR(50)). Four kinds share the column:
//   📄                    an emoji (the only kind before; any text that is not one of the prefixes below)
//   ant:RocketOutlined:blue   an Ant Design icon, with an optional color from ICON_COLORS
//   fas:house:red         a Font Awesome Free icon: fas solid, far regular, fab brands; optional color
//   media:{id}            an image from the Notes library (the backend reads this one: PageMediaSynchronizer)
// What arrives from an input can be anything, so it is normalized here before it reaches the draft.

export const ICON_MAX_LENGTH = 50

export type FaPack = 'fas' | 'far' | 'fab'

export type ParsedIcon =
  | { kind: 'emoji'; emoji: string }
  | { kind: 'ant'; name: string; color: IconColor | null }
  | { kind: 'fa'; pack: FaPack; name: string; color: IconColor | null }
  | { kind: 'media'; id: string }

/** Mid tones that read on the light and the dark theme alike, as Notion's icon colors do. */
export const ICON_COLORS = {
  gray: '#8c8c8c',
  brown: '#a27b5c',
  orange: '#e8833a',
  yellow: '#d4a72c',
  green: '#3fa66b',
  blue: '#3b82f6',
  purple: '#9b6bd6',
  pink: '#d9579a',
  red: '#e05252',
} as const

export type IconColor = keyof typeof ICON_COLORS

function color(raw: string | undefined): IconColor | null {
  return raw && raw in ICON_COLORS ? (raw as IconColor) : null
}

export function parseIcon(icon: string | null | undefined): ParsedIcon | null {
  if (!icon) return null
  const [prefix, name, third] = icon.split(':')
  if (prefix === 'ant' && name) return { kind: 'ant', name, color: color(third) }
  if ((prefix === 'fas' || prefix === 'far' || prefix === 'fab') && name) return { kind: 'fa', pack: prefix, name, color: color(third) }
  if (prefix === 'media' && name) return { kind: 'media', id: name }
  return { kind: 'emoji', emoji: icon }
}

/** The stored text of an icon; null when it would not fit the column. */
export function encodeIcon(icon: ParsedIcon): string | null {
  const text =
    icon.kind === 'emoji' ? icon.emoji
    : icon.kind === 'media' ? `media:${icon.id}`
    : `${icon.kind === 'ant' ? 'ant' : icon.pack}:${icon.name}${icon.color ? `:${icon.color}` : ''}`
  return text.length <= ICON_MAX_LENGTH ? text : null
}

/** The icon as plain text, for labels drawn as text (the graph, breadcrumbs): only an emoji has one. */
export function iconText(icon: string | null | undefined): string | null {
  const parsed = parseIcon(icon)
  return parsed?.kind === 'emoji' ? parsed.emoji : null
}

/** The same icon in another color; an emoji or an image stays as it is. */
export function recolorIcon(icon: string | null, next: IconColor | null): string | null {
  const parsed = parseIcon(icon)
  if (parsed?.kind !== 'ant' && parsed?.kind !== 'fa') return icon
  return encodeIcon({ ...parsed, color: next }) ?? icon
}

/**
 * The first grapheme of what was typed, or `null` when nothing is left. A grapheme rather than a
 * char because an emoji is routinely several code points — a flag, a skin tone, a family — and
 * slicing it by index would produce a different emoji, or half of one.
 */
export function normalizeIcon(raw: string): string | null {
  const text = raw.trim()
  if (text.length === 0) return null

  if (typeof Intl !== 'undefined' && 'Segmenter' in Intl) {
    const [first] = new Intl.Segmenter().segment(text)
    return first?.segment ?? null
  }

  // Without Segmenter, code points at least keep surrogate pairs whole.
  return [...text][0] ?? null
}
