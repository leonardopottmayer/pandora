import { richText, type BoardDocument, type BoardItem, type RichText } from '../model'
import { BRANCH_COLORS, layoutTree } from '../tree'

const COLORS = ['yellow', 'orange', 'green', 'blue', 'pink', 'purple']
// Basic shapes and library ones (spec Q7), their decorations included.
const SHAPES = ['basic.rectangle', 'basic.rounded', 'basic.ellipse', 'basic.diamond', 'basic.triangle', 'flowchart.document', 'flowchart.database', 'bpmn.gateway-event', 'uml.class', 'er.entity']
const ROUTINGS = ['straight', 'curved', 'elbow']

/** Rich text for a third of the items, so the budgets measure marks and lists (spec Q2). */
const formatted = (i: number): RichText => [
  { type: 'paragraph', content: [{ text: `Item ${i} `, marks: [{ type: 'bold' }] }, { text: 'with ' }, { text: 'a link', marks: [{ type: 'link', attrs: { href: 'https://example.com' } }] }] },
  { type: 'bulleted', content: [{ text: 'first', marks: [{ type: 'italic' }] }], children: [{ type: 'numbered', content: [{ text: 'nested', marks: [{ type: 'highlight', attrs: { color: 'yellow' } }] }] }] },
]

/** Frames take blocks of this many cells a side (49 items, spec Q4). */
const BLOCK = 7
const CELL = 240

/** A wavy line of `n` points, relative to its box. */
const scribble = (n: number): number[] =>
  Array.from({ length: n }, (_, k) => [Math.round((k / (n - 1)) * 10000) / 10000, Math.round((0.5 + 0.45 * Math.sin(k / 4)) * 10000) / 10000]).flat()

/**
 * A board of `count` stickies, shapes, images and pen strokes on a grid, a third of them joined to their right-hand neighbour by a connector
 * (spec Q3), a tenth of those bent down past the next row so they cross its connectors, with line jumps on (W2), in
 * frames of about 50 with a tenth grouped in pairs (Q4), plus a 500-node mind map (W3), 300 icons (W4) and 200 code blocks,
 * 50 grids and 200 flip cards (W6), for the performance budgets (spec §6). Same input, same board.
 */
export function generateBoard(count: number): BoardDocument {
  const columns = Math.ceil(Math.sqrt(count))
  const items: BoardItem[] = []
  for (let i = 0; i < count; i++) {
    const sticky = i % 2 === 0
    items.push({
      id: `bench-${i}`,
      type: sticky ? 'sticky' : 'shape',
      x: (i % columns) * CELL,
      y: Math.floor(i / columns) * CELL,
      w: sticky ? 200 : 160,
      h: sticky ? 200 : 100,
      rotation: i % 7 === 0 ? 15 : 0,
      z: i + 1,
      ...(sticky
        ? // A fifth of the stickies fit their text (W1 D3).
          { style: { fill: COLORS[i % COLORS.length], fontSize: i % 10 === 0 ? 'auto' : 'm' } }
        : // A tenth of the shapes see through (W1).
          { shape: SHAPES[i % SHAPES.length], style: { fill: 'white', stroke: 'gray', fontSize: 'm', ...(i % 20 === 1 ? { fillOpacity: 0.5 } : {}) } }),
      text: i % 3 === 0 ? formatted(i) : richText(`Item ${i} with a few words to wrap`),
      parent: frameId(i % columns, Math.floor(i / columns)),
    })
    // A tenth images and a tenth pen strokes (spec Q5); strokes never where a connector attaches (i % 3 === 2).
    const item = items[items.length - 1]
    if (i % 10 === 5) {
      Object.assign(item, { type: 'image', w: 200, h: 150, image: `bench-img-${i % 200}`, name: 'bench.png', style: undefined, shape: undefined, text: undefined })
    } else if (i % 30 === 2 || i % 30 === 14 || i % 30 === 26) {
      Object.assign(item, { type: 'pen', w: 200, h: 120, points: scribble(50 + (i % 151)), style: { stroke: COLORS[i % COLORS.length], strokeWidth: 'm' }, shape: undefined, text: undefined })
    }
  }
  const rows = Math.ceil(count / columns)
  for (let bx = 0; bx * BLOCK < columns; bx++) {
    for (let by = 0; by * BLOCK < rows; by++) {
      const w = Math.min(BLOCK, columns - bx * BLOCK)
      const h = Math.min(BLOCK, rows - by * BLOCK)
      items.push({
        id: frameId(bx * BLOCK, by * BLOCK),
        type: 'frame',
        x: bx * BLOCK * CELL - 20, y: by * BLOCK * CELL - 20, w: w * CELL, h: h * CELL, rotation: 0,
        z: 0,
        title: `Frame ${bx + 1}.${by + 1}`,
        style: { fill: 'none' },
      })
    }
  }
  // A tenth of the items in pairs with their right-hand neighbour in the same frame.
  for (let i = 0; i < count - 1; i += 20) {
    const col = i % columns
    if (col % BLOCK === BLOCK - 1 || col === columns - 1) continue
    const group = `bench-g${i}`
    items.push({ id: group, type: 'group', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: 0, parent: items[i].parent })
    items[i].parent = group
    items[i + 1].parent = group
  }
  for (let i = 0; i < count; i += 3) {
    if ((i + 1) % columns === 0 || i + 1 >= count) continue
    items.push({
      id: `bench-c${i}`,
      type: 'connector',
      x: 0, y: 0, w: 0, h: 0, rotation: 0,
      z: count + i + 1,
      from: { item: `bench-${i}`, anchor: 'auto' },
      to: { item: `bench-${i + 1}`, anchor: 'auto' },
      routing: ROUTINGS[(i / 3) % ROUTINGS.length],
      style: { stroke: 'gray', strokeWidth: 'm', dash: 'solid', startArrow: 'none', endArrow: 'triangle', fontSize: 's' },
      ...(i % 9 === 0 ? { label: richText('yes') } : {}),
      ...(i % 30 === 0 ? { waypoints: [(i % columns) * CELL + CELL - 20, (Math.floor(i / columns) + 1) * CELL + 220] } : {}),
    })
  }
  items.push(...mindMap(columns * CELL + 400, (rows * CELL) / 2, count * 2 + 1))
  items.push(...icons(rows * CELL + 200, count * 2 + 600))
  items.push(...structured(rows * CELL + 1600, count * 2 + 1000))
  // W5: every other grid item on a second layer (shown), to time hiding half the board; one in fifty links to the next.
  for (let i = 0; i < count; i++) {
    if (i % 2) items[i].layer = 'half'
    if (i % 50 === 0 && i + 1 < count) items[i].link = `item:bench-${i + 1}`
  }
  return { version: 1, items, board: { lineJumps: true, layers: [{ id: 'base' }, { id: 'half', name: 'Half' }] } }
}

/** A mind map of 500 nodes (W3) right of the grid: a root, 8 topics of 8 subtopics, 427 leaves, laid out. */
function mindMap(left: number, top: number, z: number): BoardItem[] {
  const nodes: BoardItem[] = []
  const add = (parent: BoardItem | null, i: number, color: string) => {
    const item: BoardItem = {
      id: `bench-m${nodes.length}`, type: 'shape', shape: 'basic.rounded', x: left, y: top, w: 160, h: 50, rotation: 0, z: z + nodes.length,
      style: { fill: 'white', stroke: color, fontSize: 'm' }, text: richText(`Node ${nodes.length}`),
      ...(parent ? { treeParent: parent.id, y: top + i } : { treeLayout: 'right' }),
    }
    nodes.push(item)
    return item
  }
  const root = add(null, 0, 'gray')
  for (let t = 0; t < 8; t++) {
    const color = BRANCH_COLORS[t % BRANCH_COLORS.length]
    const topic = add(root, t, color)
    for (let s = 0; s < 8; s++) {
      const sub = add(topic, s, color)
      // 427 leaves: 7 under the first 43 subtopics, 6 under the rest.
      for (let l = 0; l < (t * 8 + s < 43 ? 7 : 6); l++) add(sub, l, color)
    }
  }
  const kids = (id: string) => nodes.filter((n) => n.treeParent === id)
  for (const [id, at] of layoutTree(root, kids)) Object.assign(nodes.find((n) => n.id === id)!, at)
  return nodes
}

/** 300 icons (W4) in rows under the grid, half Lucide icons and half logos, a third with a label. */
const ICONS = ['lucide:server', 'lucide:database', 'lucide:cloud', 'lucide:user', 'lucide:cog', 'simple:postgresql', 'simple:redis', 'simple:docker', 'simple:kubernetes', 'simple:nginx']
function icons(top: number, z: number): BoardItem[] {
  return Array.from({ length: 300 }, (_, k) => {
    const icon = ICONS[k % ICONS.length]
    const logo = icon.startsWith('simple:')
    return {
      id: `bench-i${k}`, type: 'icon', icon, x: (k % 30) * 120, y: top + Math.floor(k / 30) * 120, w: 64, h: 64, rotation: 0, z: z + k,
      style: { ...(logo ? { fill: 'blue' } : { stroke: 'black' }), fontSize: 's' },
      ...(k % 3 === 0 ? { text: richText(`Icon ${k}`) } : {}),
    }
  })
}

/** W6: 200 code blocks of 20 to 60 lines, 50 grids of 10 rows by 5 columns, 200 flip cards, in bands under the icons. */
const LANGUAGES = ['typescript', 'python', 'csharp', 'sql', 'go']
function structured(top: number, z: number): BoardItem[] {
  const items: BoardItem[] = []
  const codeLine = (k: number, n: number) => `${'  '.repeat(n % 3)}const value${n} = compute("item ${k}", ${n}) // step ${n}`
  for (let k = 0; k < 200; k++) {
    const lines = 20 + ((k * 7) % 41)
    items.push({
      id: `bench-code${k}`, type: 'code', x: (k % 20) * 520, y: top + Math.floor(k / 20) * 1300, w: 480, h: 30 + lines * 20 + 12, rotation: 0,
      z: z + k, code: Array.from({ length: lines }, (_, n) => codeLine(k, n)).join('\n'), language: LANGUAGES[k % LANGUAGES.length],
      style: k % 4 === 0 ? { lineNumbers: true } : {},
    })
  }
  const gridTop = top + 10 * 1300
  for (let k = 0; k < 50; k++) {
    items.push({
      id: `bench-grid${k}`, type: 'grid', x: (k % 10) * 620, y: gridTop + Math.floor(k / 10) * 500, w: 560, h: 400, rotation: 0, z: z + 200 + k,
      title: `Grid ${k}`, columns: [1, 1, 1, 1, 1], header: true, style: { fill: 'white', fontSize: 's', align: 'left' },
      cells: Array.from({ length: 10 }, (_, r) => Array.from({ length: 5 }, (_, c) => ({ text: richText(r === 0 ? `Column ${c}` : `Cell ${r}.${c}`) }))),
    })
  }
  const cardTop = gridTop + 5 * 500
  for (let k = 0; k < 200; k++) {
    items.push({
      id: `bench-card${k}`, type: 'card', x: (k % 20) * 280, y: cardTop + Math.floor(k / 20) * 200, w: 240, h: 160, rotation: 0, z: z + 250 + k,
      text: richText(`Question ${k}`), back: richText(`Answer ${k}`), ...(k % 2 ? { flipped: true } : {}),
      style: { fill: 'white', backFill: COLORS[k % COLORS.length], fontSize: 'auto' },
    })
  }
  return items
}

const frameId = (col: number, row: number) => `bench-f${Math.floor(col / BLOCK)}-${Math.floor(row / BLOCK)}`
