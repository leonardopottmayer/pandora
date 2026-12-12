import type { JSONContent } from '@tiptap/core'
import { isList, type RichText, type TextBlock, type TextMark, type TextRun } from '../../engine/text'

/** The marks the board draws; the editor's schema has exactly these. */
const MARKS = ['bold', 'italic', 'underline', 'strike', 'code', 'link', 'color', 'highlight']
const MAX_DEPTH = 3

const LIST_NODE: Record<string, string> = { bulleted: 'bulletList', numbered: 'orderedList', todo: 'taskList' }
const LIST_BLOCK: Record<string, string> = { bulletList: 'bulleted', orderedList: 'numbered', taskList: 'todo' }
const checkedOf = (block: TextBlock): boolean => (block.props as { checked?: unknown } | undefined)?.checked === true

function toMarks(marks: TextMark[] | undefined): JSONContent['marks'] {
  const known = (marks ?? []).filter((m) => MARKS.includes(m.type))
  if (!known.length) return undefined
  return known.map((m) => {
    if (m.type === 'link') return { type: 'link', attrs: { href: m.attrs?.href } }
    if (m.type === 'color' || m.type === 'highlight') return { type: m.type, attrs: { color: m.attrs?.color } }
    return { type: m.type }
  })
}

function paragraph(runs: TextRun[] | undefined): JSONContent {
  const content = (runs ?? [])
    .filter((r) => r.text)
    .map((r): JSONContent => ({ type: 'text', text: r.text, marks: toMarks(r.marks) }))
  return content.length ? { type: 'paragraph', content } : { type: 'paragraph' }
}

/** Board blocks as editor nodes: runs of list items of one kind become one list. */
function toNodes(blocks: TextBlock[]): JSONContent[] {
  const nodes: JSONContent[] = []
  for (const block of blocks) {
    if (block.type === 'heading') {
      const level = (block.props as { level?: number } | undefined)?.level
      nodes.push({ ...paragraph(block.content), type: 'heading', attrs: { level: level === 2 || level === 3 ? level : 1 } })
      continue
    }
    if (block.type === 'divider') {
      nodes.push({ type: 'horizontalRule' })
      continue
    }
    if (block.type === 'quote') {
      // Quotes in a row share one blockquote, a paragraph each.
      const last = nodes[nodes.length - 1]
      if (last?.type === 'blockquote') last.content!.push(paragraph(block.content))
      else nodes.push({ type: 'blockquote', content: [paragraph(block.content)] })
      continue
    }
    if (!isList(block) && block.type !== 'todo') {
      nodes.push(paragraph(block.content))
      continue
    }
    const item: JSONContent = {
      type: block.type === 'todo' ? 'taskItem' : 'listItem',
      ...(block.type === 'todo' ? { attrs: { checked: checkedOf(block) } } : {}),
      content: [paragraph(block.content), ...toNodes(block.children ?? [])],
    }
    const last = nodes[nodes.length - 1]
    if (last?.type === LIST_NODE[block.type]) last.content!.push(item)
    else nodes.push({ type: LIST_NODE[block.type], content: [item] })
  }
  return nodes
}

/**
 * An item's text as the editor's document. Unknown block types open as paragraphs and unknown marks are left out:
 * editing an item's text rewrites it with what the board knows (until then the canvas keeps it untouched).
 */
export function toDoc(text: RichText | undefined): JSONContent {
  const content = toNodes(Array.isArray(text) ? text : [])
  return { type: 'doc', content: content.length ? content : [{ type: 'paragraph' }] }
}

function fromMarks(marks: JSONContent['marks']): TextMark[] | undefined {
  if (!marks?.length) return undefined
  return marks.map((m) => {
    if (m.type === 'link') return { type: 'link', attrs: { href: m.attrs?.href } }
    if (m.type === 'color' || m.type === 'highlight') return { type: m.type, attrs: { color: m.attrs?.color } }
    return { type: m.type }
  })
}

function runs(node: JSONContent): TextRun[] {
  return (node.content ?? [])
    .filter((n) => n.type === 'text' && n.text)
    .map((n) => {
      const marks = fromMarks(n.marks)
      return marks ? { text: n.text!, marks } : { text: n.text! }
    })
}

/** Editor nodes as board blocks; lists deeper than three levels are kept at the third. */
function fromNodes(nodes: JSONContent[], depth: number, out: TextBlock[]): TextBlock[] {
  for (const node of nodes) {
    const kind = LIST_BLOCK[node.type ?? '']
    if (!kind) {
      if (node.type === 'paragraph') out.push({ type: 'paragraph', content: runs(node) })
      if (node.type === 'heading') out.push({ type: 'heading', props: { level: node.attrs?.level ?? 1 }, content: runs(node) })
      if (node.type === 'horizontalRule') out.push({ type: 'divider' })
      if (node.type === 'blockquote') for (const p of node.content ?? []) if (p.type === 'paragraph') out.push({ type: 'quote', content: runs(p) })
      continue
    }
    for (const item of node.content ?? []) {
      const [first, ...rest] = item.content ?? []
      const block: TextBlock = { type: kind, ...(kind === 'todo' ? { props: { checked: item.attrs?.checked === true } } : {}), content: first?.type === 'paragraph' ? runs(first) : [] }
      out.push(block)
      const nested = first?.type === 'paragraph' ? rest : item.content ?? []
      if (!nested.length) continue
      if (depth + 1 < MAX_DEPTH) {
        const children = fromNodes(nested, depth + 1, [])
        if (children.length) block.children = children
      } else {
        fromNodes(nested, depth, out)
      }
    }
  }
  return out
}

/** The editor's document as an item's text. */
export function fromDoc(doc: JSONContent): RichText {
  const blocks = fromNodes(doc.content ?? [], 0, [])
  // An editor left with one empty paragraph holds no text.
  return blocks.length === 1 && blocks[0].type === 'paragraph' && !blocks[0].content?.length ? [] : blocks
}
