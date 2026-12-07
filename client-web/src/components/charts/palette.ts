import type { GlobalToken } from 'antd'

/** Colors for series without a color of their own, from the theme's preset colors so both modes read well. */
export function chartPalette(token: GlobalToken): string[] {
  return [token.blue, token.gold, token.purple, token.cyan, token.magenta, token.volcano, token.geekblue, token.lime, token.orange, token.green]
}

/**
 * One color per item: its own (a category's color) when it has one, else the next palette color. The same item
 * keeps its color across cards because the caller passes items in a stable order.
 */
export function colorsFor<T>(items: T[], own: (item: T) => string | undefined, token: GlobalToken): string[] {
  const palette = chartPalette(token)
  let next = 0
  return items.map((item) => own(item) ?? palette[next++ % palette.length])
}

/** A legend that keeps long names (cards, accounts) to one line, so a narrow card does not page its legend. */
export function shortLegend(max = 18) {
  return {
    color: {
      position: 'top',
      labelFormatter: (name: string) => (name.length > max ? `${name.slice(0, max - 1)}…` : name),
    },
  }
}
