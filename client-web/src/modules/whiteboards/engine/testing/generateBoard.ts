import { richText, type BoardDocument, type BoardItem, type RichText } from '../model'

const COLORS = ['yellow', 'orange', 'green', 'blue', 'pink', 'purple']
const SHAPES = ['basic.rectangle', 'basic.rounded', 'basic.ellipse', 'basic.diamond', 'basic.triangle']

/** Rich text for a third of the items, so the budgets measure marks and lists (spec Q2). */
const formatted = (i: number): RichText => [
  { type: 'paragraph', content: [{ text: `Item ${i} `, marks: [{ type: 'bold' }] }, { text: 'with ' }, { text: 'a link', marks: [{ type: 'link', attrs: { href: 'https://example.com' } }] }] },
  { type: 'bulleted', content: [{ text: 'first', marks: [{ type: 'italic' }] }], children: [{ type: 'numbered', content: [{ text: 'nested', marks: [{ type: 'highlight', attrs: { color: 'yellow' } }] }] }] },
]

/** A board of `count` stickies and shapes on a grid, for the performance budgets (spec §6). Same input, same board. */
export function generateBoard(count: number): BoardDocument {
  const columns = Math.ceil(Math.sqrt(count))
  const items: BoardItem[] = []
  for (let i = 0; i < count; i++) {
    const sticky = i % 2 === 0
    items.push({
      id: `bench-${i}`,
      type: sticky ? 'sticky' : 'shape',
      x: (i % columns) * 240,
      y: Math.floor(i / columns) * 240,
      w: sticky ? 200 : 160,
      h: sticky ? 200 : 100,
      rotation: i % 7 === 0 ? 15 : 0,
      z: i + 1,
      ...(sticky
        ? { style: { fill: COLORS[i % COLORS.length], fontSize: 'm' } }
        : { shape: SHAPES[i % SHAPES.length], style: { fill: 'white', stroke: 'gray', fontSize: 'm' } }),
      text: i % 3 === 0 ? formatted(i) : richText(`Item ${i} with a few words to wrap`),
    })
  }
  return { version: 1, items }
}
