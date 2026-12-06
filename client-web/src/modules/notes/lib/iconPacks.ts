import type { ComponentType, CSSProperties } from 'react'
import type { FaPack } from './pageIcon'

// The icon libraries are big (Ant about 800 icons, Font Awesome Free about 2,000), so each loads on
// its own chunk the first time an icon of it is drawn or the picker opens, never with the app.

export type AntIcons = ReadonlyMap<string, ComponentType<{ style?: CSSProperties }>>

/** A Font Awesome glyph: its view box and path(s). */
export interface FaGlyph {
  width: number
  height: number
  path: string | string[]
}

export type FaIcons = ReadonlyMap<string, FaGlyph>

export async function loadAntIcons(): Promise<AntIcons> {
  const module = (await import('@ant-design/icons')) as unknown as Record<string, unknown>
  const icons = new Map<string, ComponentType<{ style?: CSSProperties }>>()
  for (const [name, value] of Object.entries(module)) {
    if (/(Outlined|Filled|TwoTone)$/.test(name) && value) icons.set(name, value as ComponentType<{ style?: CSSProperties }>)
  }
  return icons
}

type FaDefinition = { iconName: string; icon: [number, number, unknown, unknown, string | string[]] }

export async function loadFaIcons(pack: FaPack): Promise<FaIcons> {
  const module =
    pack === 'fas' ? (await import('@fortawesome/free-solid-svg-icons')).fas
    : pack === 'far' ? (await import('@fortawesome/free-regular-svg-icons')).far
    : (await import('@fortawesome/free-brands-svg-icons')).fab
  const icons = new Map<string, FaGlyph>()
  // The pack also lists aliases under other keys; the icon's own name keeps one entry per glyph.
  for (const definition of Object.values(module as unknown as Record<string, FaDefinition>)) {
    const [width, height, , , path] = definition.icon
    icons.set(definition.iconName, { width, height, path })
  }
  return icons
}
