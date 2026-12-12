import type { TFunction } from 'i18next'

/** A shape's name in the user's language, else its pack's name for it. */
export const shapeLabel = (t: TFunction, shape: { name: string; label?: string }): string => {
  const [library, key] = shape.name.split('.')
  return t(library === 'basic' ? `whiteboards.shapes.${key}` : `whiteboards.libraries.${library}.${key}`, { defaultValue: shape.label ?? key })
}
