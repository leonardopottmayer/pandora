import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { Engine } from './Engine'
import { highlighted, loadHighlighter, runsFromHtml } from './highlight'
import type { EngineHost, EngineState } from './host'
import { codeHeight, codeType } from './items/code/code'
import { cardType } from './items/card/card'
import { cellAt, cellsOf, columnEdges, emptyCells, gridType, rowEdges, withColumn, withoutColumn, withoutRow, withRow } from './items/grid/grid'
import { richText, type BoardDocument, type BoardItem } from './model'
import { textOf } from './order'
import type { DrawEnv, TextFit } from './registry'
import { TextLayoutCache } from './textLayout'

registerBuiltins()

const grid = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'grid', x: 0, y: 0, w: 300, h: 160, rotation: 0, z: 1, title: 'Plan', cells: emptyCells(2, 3), columns: [1, 1, 1], header: true,
  style: { fill: 'white', fontSize: 's', align: 'left' }, ...fields,
})
const card = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'card', x: 0, y: 0, w: 240, h: 160, rotation: 0, z: 1, text: richText('Question'), back: richText('Answer'),
  style: { fill: 'white', backFill: 'yellow', fontSize: 'auto' }, ...fields,
})
const code = (id: string, source: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'code', x: 0, y: 0, w: 480, h: 10, rotation: 0, z: 1, code: source, language: 'typescript', style: {}, ...fields,
})

// Every word 8 units wide: a cell 100 wide minus padding holds ten words a line.
const fit: TextFit = { layout: new TextLayoutCache(), measure: (text) => text.length * 8, family: 'sans-serif' }

describe('highlighting (W6 D1)', () => {
  it('reads highlight.js HTML into runs per line, inner spans winning, entities decoded', () => {
    const lines = runsFromHtml('<span class="hljs-keyword">const</span> a = <span class="hljs-string">&quot;x&lt;\ny&quot;</span>;')
    expect(lines).toEqual([
      [{ text: 'const', scope: 'keyword' }, { text: ' a = ', scope: '' }, { text: '"x<', scope: 'string' }],
      [{ text: 'y"', scope: 'string' }, { text: ';', scope: '' }],
    ])
    expect(runsFromHtml('<span class="hljs-title function_">f</span>')).toEqual([[{ text: 'f', scope: 'title' }]])
  })

  it('draws plain until the highlighter arrives, then colors and keeps the result', async () => {
    const plain = highlighted('const a = 1', 'typescript')
    expect(plain[0].every((run) => run.scope === '')).toBe(true)
    await loadHighlighter()
    const colored = highlighted('const a = 1', 'typescript')
    expect(colored[0][0]).toEqual({ text: 'const', scope: 'keyword' })
    expect(highlighted('const a = 1', 'typescript')).toBe(colored)
    expect(highlighted('x\n\ty', 'plaintext')).toEqual([[{ text: 'x', scope: '' }], [{ text: '    y', scope: '' }]])
  })
})

describe('grid layout (W6 D3)', () => {
  it('splits its width by the column proportions, which a resize keeps', () => {
    expect(columnEdges(grid('g', { columns: [1, 2, 1] }))).toEqual([0, 75, 225, 300])
    expect(columnEdges(grid('g', { columns: [1, 2, 1], w: 600 }))).toEqual([0, 150, 450, 600])
  })

  it('makes each row as tall as its tallest cell', () => {
    const short = rowEdges(grid('g'), fit)
    const cells = emptyCells(2, 3)
    cells[1][2] = { text: richText('one\ntwo\nthree') }
    const tall = rowEdges(grid('g', { cells }), fit)
    expect(tall[1] - tall[0]).toBe(short[1] - short[0])
    expect(tall[2] - tall[1]).toBeGreaterThan(short[2] - short[1])
    expect(gridType.fitHeight!(grid('g', { cells }), fit)).toBe(Math.ceil(tall[2]))
  })

  it('finds the cell under a point, none in the title', () => {
    const item = grid('g')
    const rows = rowEdges(item, fit)
    expect(cellAt(item, { x: 150, y: rows[1] + 2 }, fit)).toEqual({ row: 1, column: 1 })
    expect(cellAt(item, { x: 150, y: 10 }, fit)).toBeNull()
  })

  it('adds and removes rows and columns, never the last one', () => {
    const item = grid('g')
    expect(cellsOf({ ...item, ...withRow(item, 1) } as BoardItem)).toHaveLength(3)
    const wider = { ...item, ...withColumn(item, 0) } as BoardItem
    expect(cellsOf(wider)[0]).toHaveLength(4)
    expect((wider.columns as number[]).length).toBe(4)
    expect(cellsOf({ ...item, ...withoutRow(item, 0) } as BoardItem)).toHaveLength(1)
    const one = grid('g', { cells: [[{}]], columns: [1] })
    expect(withoutRow(one, 0)).toEqual({})
    expect(withoutColumn(one, 0)).toEqual({})
  })

  it('moves a column line, the columns staying apart', () => {
    const item = grid('g')
    expect(gridType.divider!.at(item, { x: 101, y: 80 }, 4)).toBe(0)
    expect(gridType.divider!.at(item, { x: 101, y: 10 }, 4)).toBeNull()
    expect(gridType.divider!.move(item, 0, { x: 150, y: 80 })).toEqual({ columns: [150, 50, 100] })
    expect(gridType.divider!.move(item, 0, { x: 190, y: 80 })).toEqual({ columns: [160, 40, 100] })
  })
})

describe('text of structured items (W6)', () => {
  it('find and the list read the code, every cell and both sides of a card', () => {
    const cells = emptyCells(1, 2)
    cells[0][1] = { text: richText('Owner') }
    expect(textOf(code('c', 'SELECT 1'))).toBe('SELECT 1')
    expect(textOf(grid('g', { cells }))).toBe('Plan\nOwner')
    expect(textOf(card('k'))).toBe('Question\nAnswer')
  })

  it('a code block is as tall as its lines', () => {
    expect(codeType.fitHeight!(code('c', 'a\nb'), fit)).toBe(codeHeight('a\nb'))
    expect(codeHeight('')).toBeLessThan(codeHeight('a\nb'))
  })

  it('every type draws on a plain context, zoomed in and far out', () => {
    const ctx = new Proxy({}, { get: (_, key) => (key === 'measureText' ? () => ({ width: 8 }) : () => {}), set: () => true }) as CanvasRenderingContext2D
    const host = { color: () => '#ffffff', fontFamily: 'sans-serif' } as unknown as EngineHost
    for (const lod of [false, true]) {
      const env: DrawEnv = { ctx, host, zoom: lod ? 0.1 : 1, dpr: 1, images: { get: () => null }, lod, layout: new TextLayoutCache(), measure: fit.measure }
      expect(() => codeType.draw(code('c', 'const a = 1\n  return a', { style: { lineNumbers: true } }), env)).not.toThrow()
      expect(() => gridType.draw(grid('g'), env)).not.toThrow()
      expect(() => cardType.draw(card('k', { flipped: true }), env)).not.toThrow()
    }
  })
})

describe('Engine W6', () => {
  beforeAll(() => {
    const ctx = new Proxy({}, { get: (_, key) => (key === 'measureText' ? () => ({ width: 10 }) : () => {}), set: () => true })
    HTMLCanvasElement.prototype.getContext = vi.fn(() => ctx) as never
    globalThis.ResizeObserver ??= class {
      observe() {}
      disconnect() {}
    } as never
    HTMLElement.prototype.setPointerCapture = () => {}
    HTMLElement.prototype.hasPointerCapture = () => false
  })

  function open(initial: BoardItem[]) {
    const edits: string[] = []
    let state: EngineState | null = null
    const host: EngineHost = {
      color: () => '#ffffff', fontFamily: 'sans-serif', onChange: () => {}, onStateChange: (s) => (state = s),
      onEditText: (item, slot) => edits.push(`${item.id}:${slot}`), onEditTitle: () => {}, onShortcuts: () => {},
      image: () => new Promise(() => {}), uploadImage: async () => null, openLink: () => {}, onFind: () => {}, onMissingItem: () => {}, text: () => '',
    }
    const doc: BoardDocument = { version: 1, items: initial }
    const engine = new Engine(document.createElement('div'), host, doc)
    Object.assign((engine as unknown as { view: object }).view, { x: 0, y: 0, zoom: 1 })
    const el = (engine as unknown as { container: HTMLElement }).container
    const fire = (type: string, x: number, y: number) =>
      el.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: x, clientY: y, button: 0, bubbles: true }), { pointerId: 1 }))
    const click = (x: number, y: number) => {
      fire('pointerdown', x, y)
      fire('pointerup', x, y)
    }
    const get = (id: string) => engine.getDocument().items.find((i) => i.id === id)!
    const dblclick = (x: number, y: number) => fire('dblclick', x, y)
    return { engine, click, dblclick, get, edits, state: () => state! }
  }

  it('fits a code block and a grid to their content when the board opens', () => {
    const { get } = open([code('c', 'a\nb\nc'), grid('g', { x: 600, h: 5 })])
    expect(get('c').h).toBe(codeHeight('a\nb\nc'))
    expect(get('g').h).toBeGreaterThan(40)
  })

  it('writes code typed in its editor back, its height following, in one undo step', () => {
    const { engine, get } = open([code('c', 'a')])
    const before = get('c').h
    engine.setText('c', richText('a\nb\nc'), 'code')
    expect(get('c').code).toBe('a\nb\nc')
    expect(get('c').h).toBe(codeHeight('a\nb\nc'))
    engine.undo()
    expect(get('c').code).toBe('a')
    expect(get('c').h).toBe(before)
  })

  it('writes a cell, picks it, and moves on with Tab, Shift+Tab and Enter', () => {
    const { engine, get, edits } = open([grid('g')])
    engine.setText('g', richText('Step'), '0:0')
    expect(cellsOf(get('g'))[0][0].text).toEqual(richText('Step'))
    engine.setText('g', richText('Board'), 'title')
    expect(get('g').title).toBe('Board')
    engine.editCell('g', '0:2', 'next')
    engine.editCell('g', '1:0', 'previous')
    engine.editCell('g', '0:1', 'below')
    engine.editCell('g', '1:2', 'next')
    expect(edits).toEqual(['g:1:0', 'g:0:2', 'g:1:1'])
    expect(engine.gridCell()).toEqual({ id: 'g', row: 1, column: 1 })
  })

  it('a click on a selected grid picks the cell under it; rows added around it come off with undo', () => {
    const { engine, click, get } = open([grid('g')])
    engine.select(['g'])
    const y = rowEdges(get('g'))[1] + 5
    click(250, y)
    expect(engine.gridCell()).toEqual({ id: 'g', row: 1, column: 2 })
    engine.setGrid('g', withRow(get('g'), 2))
    expect(cellsOf(get('g'))).toHaveLength(3)
    engine.undo()
    expect(cellsOf(get('g'))).toHaveLength(2)
  })

  it('a double-click opens the cell, title or code under it', () => {
    const { dblclick, get, edits } = open([grid('g'), code('c', 'a', { x: 600 })])
    dblclick(150, 10)
    dblclick(250, rowEdges(get('g'))[1] + 5)
    dblclick(700, 20)
    expect(edits).toEqual(['g:title', 'g:1:2', 'c:code'])
  })

  it('the turn button flips a card, and undo turns it back', () => {
    const { engine, click, get } = open([card('k')])
    click(240 - 18, 160 - 18)
    expect(get('k').flipped).toBe(true)
    engine.undo()
    expect(get('k').flipped).toBeUndefined()
  })

  it('a find match only on a card back turns it over', () => {
    const { engine, get } = open([card('k'), card('q', { x: 400, text: richText('Answer too') })])
    expect(engine.find('answer')).toEqual(['k', 'q'])
    engine.showFound('q')
    expect(get('q').flipped).toBeUndefined()
    engine.showFound('k')
    expect(get('k').flipped).toBe(true)
  })

  it('new structured items open for typing on their first part', () => {
    const { engine, click, edits } = open([])
    for (const [tool, x] of [['grid', 0], ['code', 1000], ['card', 2000]] as const) {
      engine.setTool(tool)
      click(x, 0)
    }
    expect(edits.map((e) => e.slice(e.indexOf(':') + 1))).toEqual(['title', 'code', 'text'])
  })
})
