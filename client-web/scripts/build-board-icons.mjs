// Builds the whiteboard icon sets (W4 D2, D3) from the pinned dev dependencies lucide-static and simple-icons:
// one JSON per set for the web (loaded on demand) and the names list the backend checks (D5).
// Run from client-web after changing either package's version: node scripts/build-board-icons.mjs
import { readFileSync, writeFileSync } from 'node:fs'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const web = new URL('../src/modules/whiteboards/icons/', import.meta.url)
const backend = new URL('../../backend/src/Modules/Whiteboards/Pottmayer.Pandora.Modules.Whiteboards.Domain/IconSets/icons.json', import.meta.url)

// Two decimals on a 24-unit grid is a 25th of a pixel at 600 px: enough, and a third smaller.
// Numbers written back to back (".727.001") stay apart once rounded: a whole result gets a space before a number that
// starts with a dot ("1.999.5" is 2 then .5), and one after a number when it starts with a digit (".73" then "0").
const short = (d) =>
  d.replace(/-?\d*\.\d+/g, (x, at, all) => {
    const n = String(+Number(x).toFixed(2)).replace(/^(-?)0\./, '$1.')
    const before = /[\d.]/.test(all[at - 1] ?? '') && /^\d/.test(n) ? ' ' : ''
    const after = !n.includes('.') && all[at + x.length] === '.' ? ' ' : ''
    return before + n + after
  })

// Check: rounding keeps every number of every path, each within a hundredth.
const numbers = (d) => d.match(/-?\d*\.?\d+(?:e-?\d+)?/g).map(Number)
function checked(d) {
  const out = short(d)
  const [a, b] = [numbers(out), numbers(d)]
  if (a.length !== b.length || a.some((x, i) => Math.abs(x - b[i]) > 0.006)) throw new Error(`Rounding broke the path ${d.slice(0, 60)}`)
  return out
}

// Lucide: every element as path data, all stroked alike (width 2, round), so one path per icon.
const circle = (cx, cy, rx, ry = rx) => `M${cx - rx} ${cy}a${rx} ${ry} 0 1 0 ${rx * 2} 0a${rx} ${ry} 0 1 0 ${-rx * 2} 0`
function rect({ x = 0, y = 0, width, height, rx = 0, ry = rx }) {
  ;[x, y, width, height, rx, ry] = [x, y, width, height, rx, ry].map(Number)
  if (!rx) return `M${x} ${y}h${width}v${height}h${-width}Z`
  return `M${x + rx} ${y}h${width - 2 * rx}a${rx} ${ry} 0 0 1 ${rx} ${ry}v${height - 2 * ry}a${rx} ${ry} 0 0 1 ${-rx} ${ry}h${-(width - 2 * rx)}a${rx} ${ry} 0 0 1 ${-rx} ${-ry}v${-(height - 2 * ry)}a${rx} ${ry} 0 0 1 ${rx} ${-ry}Z`
}
const element = {
  // A path of its own may start with a relative m, from (0, 0): joined after another, it would start from that one's end.
  path: (a) => (a.d.startsWith('m') ? `M0 0${a.d}` : a.d),
  rect,
  circle: (a) => circle(+a.cx, +a.cy, +a.r),
  ellipse: (a) => circle(+a.cx, +a.cy, +a.rx, +a.ry),
  line: (a) => `M${a.x1} ${a.y1}L${a.x2} ${a.y2}`,
  polyline: (a) => `M${a.points.trim().split(/[\s,]+/).join(' ')}`,
}
const nodes = JSON.parse(readFileSync(require.resolve('lucide-static/icon-nodes.json'), 'utf8'))
const lucide = Object.fromEntries(
  Object.entries(nodes).sort(([a], [b]) => a.localeCompare(b)).map(([name, parts]) => [name, checked(parts.map(([tag, a]) => element[tag](a)).join(''))]),
)

// Simple Icons: the slugs in board-logos.txt (the whole set is over 1 MB gzipped, D3), one filled path each, its
// brand color and title.
const wanted = readFileSync(new URL('board-logos.txt', import.meta.url), 'utf8').split(/\r?\n/).filter((l) => l && !l.startsWith('#'))
const all = new Map(Object.values(await import('simple-icons')).map((i) => [i.slug, i]))
const missing = wanted.filter((slug) => !all.has(slug))
if (missing.length) throw new Error(`Not in simple-icons: ${missing.join(', ')}`)
const si = wanted.map((slug) => all.get(slug))
const simple = Object.fromEntries(si.sort((a, b) => a.slug.localeCompare(b.slug)).map((i) => [i.slug, [checked(i.path), i.hex, i.title]]))

writeFileSync(new URL('lucide.json', web), JSON.stringify(lucide))
writeFileSync(new URL('simple.json', web), JSON.stringify(simple))
writeFileSync(
  backend,
  JSON.stringify({ lucide: Object.keys(lucide), simple: Object.fromEntries(Object.entries(simple).map(([k, [, hex]]) => [k, `#${hex}`])) }),
)
console.log(`lucide ${Object.keys(lucide).length}, simple ${Object.keys(simple).length}`)
