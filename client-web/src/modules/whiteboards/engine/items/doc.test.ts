import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { TextLayoutCache, LINE_HEIGHT } from '../textLayout'
import type { TextBlock } from '../text'
import { docType, toggleTodo } from './doc'

// Every character 10 px wide: lines are easy to predict.
const fit = { layout: new TextLayoutCache(), measure: (text: string) => text.length * 10, family: 'sans' }
const todo = (text: string, checked = false, children?: TextBlock[]): TextBlock => ({ type: 'todo', props: { checked }, content: [{ text }], ...(children ? { children } : {}) })
const doc = (text: TextBlock[]): BoardItem =>
  ({ id: 'd', type: 'doc', x: 0, y: 0, w: 564, h: 1000, rotation: 0, z: 1, data: { text, style: { fontSize: 's', align: 'left' } } }) as BoardItem

describe('doc', () => {
  it('ticks the nth to-do, nested ones counted in order', () => {
    const text = [todo('a', false, [todo('b')]), todo('c', true)]
    const toggled = toggleTodo(text, 1)
    expect(toggled[0].children![0].props).toEqual({ checked: true })
    expect(toggleTodo(text, 2)[1].props).toEqual({ checked: false })
  })

  it('a click on a to-do box ticks it; a click on its text does not', () => {
    const size = 14
    const heading: TextBlock = { type: 'heading', props: { level: 1 }, content: [{ text: 'Title' }] }
    const item = doc([heading, todo('first'), todo('second')])
    // The page's margin is 32; the heading's line is 1.6 times taller; the second to-do is the third line.
    const y = 32 + size * 1.6 * LINE_HEIGHT + size * LINE_HEIGHT * 1.5
    const box = (docType.click!(item, { x: 32 + size * 1.5 - 4 - 10, y }, fit)?.text as TextBlock[] | undefined)
    expect(box?.[2].props).toEqual({ checked: true })
    expect(docType.click!(item, { x: 300, y }, fit)).toBeNull()
  })

  it('grows with its text, a heading taller than a line', () => {
    const one = docType.fitHeight!(doc([{ type: 'paragraph', content: [{ text: 'x' }] }]), fit)
    const titled = docType.fitHeight!(doc([{ type: 'heading', props: { level: 1 }, content: [{ text: 'x' }] }]), fit)
    expect(titled).toBeGreaterThan(one)
  })
})
