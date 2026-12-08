import type { RichText } from './model'

export type Measure = (text: string, font: string) => number

export const FONT_SIZES: Record<string, number> = { s: 14, m: 18, l: 28, xl: 40 }
export const LINE_HEIGHT = 1.3

export const fontSizeOf = (style: unknown): number =>
  FONT_SIZES[(style as { fontSize?: string } | undefined)?.fontSize ?? 'm'] ?? FONT_SIZES.m

export const fontOf = (size: number, family: string): string => `${size}px ${family}`

/**
 * Breaks rich text into lines that fit `width`: words wrap, a word longer than the line breaks by letters, every
 * paragraph starts a new line. The HTML editor uses the same width, font and line height, so nothing jumps.
 */
export function layoutText(text: RichText, width: number, font: string, measure: Measure): string[] {
  const lines: string[] = []
  for (const paragraph of text) {
    const words = paragraph.content.map((run) => run.text).join('').split(/(\s+)/).filter(Boolean)
    let line = ''
    for (const word of words) {
      const candidate = line + word
      if (measure(candidate, font) <= width || !line.trim()) {
        line = candidate
      } else {
        lines.push(line.trimEnd())
        line = word.trimStart()
      }
      // A single word wider than the line: cut it where it overflows.
      while (measure(line, font) > width && line.length > 1) {
        let cut = line.length - 1
        while (cut > 1 && measure(line.slice(0, cut), font) > width) cut--
        lines.push(line.slice(0, cut))
        line = line.slice(cut)
      }
    }
    lines.push(line.trimEnd())
  }
  return lines
}

/** Lines per text value: the text array is replaced on every edit, so it is the cache key with the width and font. */
export class TextLayoutCache {
  private cache = new WeakMap<object, { key: string; lines: string[] }>()

  lines(text: RichText, width: number, font: string, measure: Measure): string[] {
    const key = `${width}|${font}`
    const hit = this.cache.get(text)
    if (hit?.key === key) return hit.lines
    const lines = layoutText(text, width, font, measure)
    this.cache.set(text, { key, lines })
    return lines
  }
}
