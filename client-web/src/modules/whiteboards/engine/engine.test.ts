import { describe, expect, it } from 'vitest'
import { registerBuiltins } from './builtins'
import { AddItems, History, PatchItems, RemoveItems, patchOf } from './commands'
import { bounds, center, rotate, toLocal } from './geometry'
import { parseDocument, plainText, richText, type BoardItem, type RichText } from './model'
import { itemType, shapeOf } from './registry'
import { GridIndex } from './spatial'
import { ItemStore } from './store'
import type { EngineHost } from './host'
import { inkOn, linkAt } from './items/drawText'
import { layoutText, TextLayoutCache } from './textLayout'
import { resize, rotation } from './tools/transform'
import { Viewport } from './viewport'
import { generateBoard } from './testing/generateBoard'

registerBuiltins()

const item = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'sticky', x: 0, y: 0, w: 100, h: 100, rotation: 0, z: 1, ...fields,
})

describe('parseDocument', () => {
  it('drops broken items and keeps unknown fields', () => {
    const doc = parseDocument({
      version: 1,
      theme: 'x',
      items: [item('a', { future: 1 }), item('a'), { id: 'b', type: 'sticky', x: 0 }, item('c', { w: 0 }), item('d', { type: 'mindmap' })],
    })
    expect(doc.items.map((i) => i.id)).toEqual(['a', 'd'])
    expect(doc.items[0].future).toBe(1)
    expect(doc.theme).toBe('x')
  })

  it('reads garbage as an empty board', () => {
    expect(parseDocument(null).items).toEqual([])
  })

  it('round-trips plain text', () => {
    expect(plainText(richText('a\nb'))).toBe('a\nb')
  })
})

describe('History', () => {
  it('undoes and redoes add, patch and remove', () => {
    const store = new ItemStore()
    const history = new History(store)
    history.run(new AddItems([item('a')]))
    history.run(new PatchItems([patchOf(store.get('a')!, { x: 50 })]))
    history.run(new RemoveItems([store.get('a')!]))
    expect(store.has('a')).toBe(false)
    history.undo()
    expect(store.get('a')!.x).toBe(50)
    history.undo()
    expect(store.get('a')!.x).toBe(0)
    history.redo()
    expect(store.get('a')!.x).toBe(50)
    history.run(new PatchItems([patchOf(store.get('a')!, { y: 5 })]))
    expect(history.canRedo).toBe(false)
  })

  it('keeps at most 500 steps', () => {
    const store = new ItemStore([item('a')])
    const history = new History(store)
    for (let i = 1; i <= 600; i++) history.run(new PatchItems([patchOf(store.get('a')!, { x: i })]))
    let steps = 0
    while (history.undo()) steps++
    expect(steps).toBe(500)
    expect(store.get('a')!.x).toBe(100)
  })
})

describe('Viewport', () => {
  it('converts both ways and zooms around the cursor', () => {
    const view = new Viewport()
    view.zoomAt(2, { x: 100, y: 100 })
    expect(view.toBoard({ x: 100, y: 100 })).toEqual({ x: 100, y: 100 })
    const p = view.toScreen({ x: 30, y: 40 })
    expect(view.toBoard(p)).toEqual({ x: 30, y: 40 })
  })

  it('clamps the zoom and fits at most 100%', () => {
    const view = new Viewport()
    view.zoomAt(100, { x: 0, y: 0 })
    expect(view.zoom).toBe(8)
    view.fit({ x: 0, y: 0, w: 10, h: 10 }, 800, 600)
    expect(view.zoom).toBe(1)
  })
})

describe('GridIndex and ItemStore', () => {
  it('finds items in a rectangle, also far zoomed out', () => {
    const store = new ItemStore([item('a'), item('b', { x: 5000, y: 5000, z: 2 })])
    expect(store.inRect({ x: -10, y: -10, w: 50, h: 50 }).map((i) => i.id)).toEqual(['a'])
    expect(store.inRect({ x: -1e7, y: -1e7, w: 2e7, h: 2e7 }).map((i) => i.id)).toEqual(['a', 'b'])
  })

  it('forgets removed and moved ids', () => {
    const index = new GridIndex()
    index.set('a', { x: 0, y: 0, w: 10, h: 10 })
    index.set('a', { x: 2000, y: 0, w: 10, h: 10 })
    expect(index.query({ x: 0, y: 0, w: 10, h: 10 }).has('a')).toBe(false)
    index.remove('a')
    expect(index.query({ x: 2000, y: 0, w: 10, h: 10 }).size).toBe(0)
  })

  it('handles a 20,000 item board', () => {
    const store = new ItemStore(generateBoard(20_000).items)
    // 20,000 stickies and shapes, a connector for a third of them, frames of 49, a group for every 20th and the
    // 500-node mind map (W3), 300 icons (W4) and 450 code blocks, grids and flip cards (W6).
    expect(store.size).toBe(29_170)
    expect(store.inRect({ x: 0, y: 0, w: 1000, h: 800 }).length).toBeLessThan(70)
  })
})

describe('shapes', () => {
  it('know their inside', () => {
    expect(shapeOf('basic.ellipse')!.contains(100, 50, 5, 5)).toBe(false)
    expect(shapeOf('basic.ellipse')!.contains(100, 50, 50, 25)).toBe(true)
    expect(shapeOf('basic.diamond')!.contains(100, 100, 10, 10)).toBe(false)
    expect(shapeOf('basic.triangle')!.contains(100, 100, 50, 90)).toBe(true)
    expect(shapeOf('basic.triangle')!.contains(100, 100, 5, 5)).toBe(false)
  })

  it('hit-test a rotated item in its own frame', () => {
    const square = item('a', { rotation: 45 })
    const corner = { x: 2, y: 2 }
    expect(toLocal(square, corner).x).toBeLessThan(0)
    expect(bounds(square).w).toBeCloseTo(141.42, 1)
  })
})

describe('registry', () => {
  it('falls back for unknown types', () => {
    expect(itemType('mindmap').type).toBe('__unknown__')
    expect(itemType('sticky').type).toBe('sticky')
  })
})

describe('layoutText', () => {
  // Every character is 10 wide, bold ones 12: enough to see fonts change the wrapping.
  const measure = (text: string, font: string) => text.length * (font.includes('bold') ? 12 : 10)
  const box = { width: 50, height: 1000, size: 10, family: 'f', align: 'left' as const }
  const texts = (lines: ReturnType<typeof layoutText>) => lines.map((l) => l.segments.map((s) => s.text).join(''))

  it('wraps words and breaks long ones', () => {
    expect(texts(layoutText(richText('aa bb cc'), box, measure))).toEqual(['aa bb', 'cc'])
    expect(texts(layoutText(richText('abcdefgh'), { ...box, width: 30 }, measure))).toEqual(['abc', 'def', 'gh'])
    expect(texts(layoutText(richText('a\nb'), box, measure))).toEqual(['a', 'b'])
  })

  it('measures each run in its own font and wraps across runs', () => {
    const text: RichText = [{ type: 'paragraph', content: [{ text: 'aa ' }, { text: 'bb', marks: [{ type: 'bold' }] }, { text: ' c' }] }]
    const [first, second] = layoutText(text, box, measure)
    expect(first.segments.map((s) => [s.text, s.x, s.width])).toEqual([['aa', 0, 20]])
    expect(second.segments.map((s) => [s.text, s.x, s.width])).toEqual([['bb', 0, 24], [' c', 24, 20]])
    expect(texts(layoutText(text, { ...box, width: 100 }, measure))).toEqual(['aa bb c'])
  })

  it('aligns paragraphs and keeps lists left', () => {
    const centered = layoutText(richText('ab'), { ...box, width: 100, align: 'center' }, measure)
    expect(centered[0].segments[0].x).toBe(40)
    const right = layoutText(richText('ab'), { ...box, width: 100, align: 'right' }, measure)
    expect(right[0].segments[0].x).toBe(80)
    const list: RichText = [{ type: 'bulleted', content: [{ text: 'ab' }] }]
    expect(layoutText(list, { ...box, width: 100, align: 'center' }, measure)[0].segments[0].x).toBe(15)
  })

  it('numbers and indents nested lists', () => {
    const text: RichText = [
      { type: 'numbered', content: [{ text: 'a' }], children: [
        { type: 'numbered', content: [{ text: 'b' }] },
        { type: 'numbered', content: [{ text: 'c' }], children: [{ type: 'bulleted', content: [{ text: 'd' }] }] },
      ] },
      { type: 'numbered', content: [{ text: 'e' }] },
      { type: 'paragraph', content: [{ text: 'f' }] },
      { type: 'numbered', content: [{ text: 'g' }] },
    ]
    const lines = layoutText(text, { ...box, width: 200 }, measure)
    expect(lines.map((l) => l.marker?.text ?? null)).toEqual(['1.', 'a.', 'b.', '▪', '2.', null, '1.'])
    expect(lines.map((l) => l.segments[0].x)).toEqual([15, 30, 30, 45, 15, 0, 15])
    expect(plainText(text)).toBe('1. a\n  1. b\n  2. c\n    - d\n2. e\nf\n1. g')
  })

  it('cuts what does not fit with an ellipsis', () => {
    const lines = layoutText(richText('aaaa bbbb cccc'), { ...box, height: 26 }, measure)
    expect(texts(lines)).toEqual(['aaaa', 'bbbb…'])
  })
})

describe('text ink and links', () => {
  const color: EngineHost['color'] = (c) => ({ white: '#ffffff', black: '#1f1f1f', ink: 'dark', inkOnDark: 'light' })[c] ?? c

  it('picks dark text on light fills and light text on dark ones', () => {
    expect(inkOn(color, 'white')).toBe('dark')
    expect(inkOn(color, 'black')).toBe('light')
    expect(inkOn(color, '#ffeb3b')).toBe('dark')
  })

  it('finds the link under a point', () => {
    const measure = (text: string) => text.length * 10
    const sticky = item('a', {
      w: 200, h: 100, style: { fontSize: 's', align: 'left' },
      text: [{ type: 'paragraph', content: [{ text: 'see ' }, { text: 'docs', marks: [{ type: 'link', attrs: { href: 'https://x.dev' } }] }] }],
    })
    const box = { x: 0, y: 0, w: 200, h: 100 }
    const cache = new TextLayoutCache()
    expect(linkAt(sticky, box, { x: 50, y: 50 }, cache, measure, 'f')).toBe('https://x.dev')
    expect(linkAt(sticky, box, { x: 10, y: 50 }, cache, measure, 'f')).toBeNull()
  })
})

describe('transform', () => {
  it('resizes from a corner keeping the opposite one', () => {
    const box = { x: 0, y: 0, w: 100, h: 100, rotation: 0 }
    expect(resize(box, 'se', { x: 150, y: 120 }, false)).toEqual({ x: 0, y: 0, w: 150, h: 120, rotation: 0 })
    expect(resize(box, 'nw', { x: 200, y: 200 }, false)).toMatchObject({ x: 92, y: 92, w: 8, h: 8 })
    expect(resize(box, 'se', { x: 200, y: 120 }, true)).toMatchObject({ w: 200, h: 200 })
  })

  it('keeps the fixed side of a rotated item in place', () => {
    const box = { x: 0, y: 0, w: 100, h: 50, rotation: 90 }
    const westMiddle = (b: typeof box) => rotate({ x: b.x, y: b.y + b.h / 2 }, center(b), b.rotation)
    // Rotated 90°, the item's east side points down the board: dragging it down grows the width.
    const after = resize(box, 'e', { x: 50, y: 175 }, false)
    expect(after.w).toBeCloseTo(200)
    expect(westMiddle(after).x).toBeCloseTo(westMiddle(box).x)
    expect(westMiddle(after).y).toBeCloseTo(westMiddle(box).y)
  })

  it('rotates towards the pointer and snaps', () => {
    const box = { x: 0, y: 0, w: 100, h: 100, rotation: 0 }
    expect(rotation(box, { x: 50, y: -100 }, false)).toBeCloseTo(0)
    expect(rotation(box, { x: 200, y: 50 }, false)).toBeCloseTo(90)
    expect(rotation(box, { x: 200, y: 60 }, true)).toBe(90)
  })
})
