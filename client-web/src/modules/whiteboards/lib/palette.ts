/** The board palette (spec §4) per theme: dark mode darkens the fills so light text stays readable. */
const LIGHT: Record<string, string> = {
  white: '#ffffff', gray: '#8c8c8c', black: '#1f1f1f', yellow: '#fff59d', orange: '#ffcc80', red: '#ef9a9a',
  pink: '#f8bbd0', purple: '#d1c4e9', blue: '#bbdefb', cyan: '#b2ebf2', green: '#c8e6c9', lime: '#e6ee9c',
  canvas: '#f7f7f5', grid: '#d9d9d6', ink: '#1f1f1f', inkOnDark: '#f5f5f5', link: '#0958d9', linkOnDark: '#69b1ff', muted: '#8c8c8c', selection: '#1677ff',
}

const DARK: Record<string, string> = {
  white: '#2b2b2b', gray: '#8c8c8c', black: '#e8e8e8', yellow: '#6b5d1a', orange: '#6e4a1c', red: '#6b2c2c',
  pink: '#6b2c4a', purple: '#4a3a6b', blue: '#24486b', cyan: '#1f5a60', green: '#2e5a33', lime: '#4f5a1f',
  canvas: '#161616', grid: '#333333', ink: '#1f1f1f', inkOnDark: '#ececec', link: '#0958d9', linkOnDark: '#69b1ff', muted: '#8c8c8c', selection: '#4096ff',
}

export const PALETTE_NAMES = ['white', 'gray', 'black', 'yellow', 'orange', 'red', 'pink', 'purple', 'blue', 'cyan', 'green', 'lime']

export const boardColor = (name: string, isDark: boolean): string => (isDark ? DARK : LIGHT)[name] ?? name
