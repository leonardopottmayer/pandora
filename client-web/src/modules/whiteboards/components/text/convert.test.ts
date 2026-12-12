import type { JSONContent } from '@tiptap/core'
import { describe, expect, it } from 'vitest'
import type { RichText } from '../../engine/text'
import { fromDoc, toDoc } from './convert'

describe('board text ↔ editor document', () => {
  it('round-trips a document: headings, to-dos with sub-to-dos, quotes in a row and dividers', () => {
    const text: RichText = [
      { type: 'heading', props: { level: 2 }, content: [{ text: 'Plan' }] },
      { type: 'todo', props: { checked: true }, content: [{ text: 'Draft' }], children: [{ type: 'todo', props: { checked: false }, content: [{ text: 'Outline' }] }] },
      { type: 'quote', content: [{ text: 'One' }] },
      { type: 'quote', content: [{ text: 'Two' }] },
      { type: 'divider' },
      { type: 'paragraph', content: [{ text: 'End' }] },
    ]
    const doc = toDoc(text)
    expect(doc.content!.map((n) => n.type)).toEqual(['heading', 'taskList', 'blockquote', 'horizontalRule', 'paragraph'])
    expect(fromDoc(doc)).toEqual(text)
  })

  it('round-trips marks and nested lists', () => {
    const text: RichText = [
      { type: 'paragraph', content: [{ text: 'Due ', marks: [{ type: 'bold' }] }, { text: 'Friday' }] },
      { type: 'bulleted', content: [{ text: 'docs', marks: [{ type: 'link', attrs: { href: 'https://x.dev' } }] }], children: [
        { type: 'numbered', content: [{ text: 'api', marks: [{ type: 'color', attrs: { color: 'red' } }, { type: 'italic' }] }] },
        { type: 'numbered', content: [{ text: 'guide', marks: [{ type: 'highlight', attrs: { color: 'yellow' } }] }] },
      ] },
      { type: 'bulleted', content: [{ text: 'site', marks: [{ type: 'strike' }, { type: 'underline' }, { type: 'code' }] }] },
    ]
    const doc = toDoc(text)
    expect(doc.content!.map((n) => n.type)).toEqual(['paragraph', 'bulletList'])
    expect(fromDoc(doc)).toEqual(text)
  })

  it('opens unknown blocks as paragraphs and drops unknown marks', () => {
    const doc = toDoc([{ type: 'toggle', content: [{ text: 'x', marks: [{ type: 'comment' }, { type: 'bold' }] }] }])
    expect(fromDoc(doc)).toEqual([{ type: 'paragraph', content: [{ text: 'x', marks: [{ type: 'bold' }] }] }])
  })

  it('keeps lists at most three levels deep', () => {
    const level = (inner: JSONList[]): JSONList => ({ type: 'bulletList', content: [{ type: 'listItem', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'x' }] }, ...inner] }] })
    const doc = { type: 'doc', content: [level([level([level([level([])])])])] }
    const text = fromDoc(doc)
    expect(text[0].children![0].children![0].children).toBeUndefined()
    expect(text[0].children![0].children).toHaveLength(2)
  })

  it('an empty editor is no text, and no text opens as one empty paragraph', () => {
    expect(fromDoc(toDoc([]))).toEqual([])
    expect(toDoc(undefined)).toEqual({ type: 'doc', content: [{ type: 'paragraph' }] })
  })
})

type JSONList = JSONContent
