import { Extension, Mark, type AnyExtension } from '@tiptap/core'
import StarterKit from '@tiptap/starter-kit'
import { TaskItem, TaskList } from '@tiptap/extension-list'

export const SAFE_LINK = /^(https?:|mailto:)/i

/** A typed address as a link: `example.com` gets https; only http, https and mailto pass. */
export function linkOf(typed: string): string | null {
  const value = typed.trim()
  if (!value) return null
  const href = /^[a-z][a-z0-9+.-]*:/i.test(value) ? value : `https://${value}`
  return SAFE_LINK.test(href) ? href : null
}

/** A color on a stretch of text (`color`) or behind it (`highlight`): a board palette name or `#rrggbb`. */
const colorMark = (name: 'color' | 'highlight', css: 'color' | 'background-color', resolve: (c: string) => string) =>
  Mark.create({
    name,
    addAttributes() {
      return { color: { default: null } }
    },
    parseHTML() {
      return [{ tag: `span[data-${name}]`, getAttrs: (element) => ({ color: element.getAttribute(`data-${name}`) }) }]
    },
    renderHTML({ mark }) {
      return ['span', { [`data-${name}`]: mark.attrs.color, style: `${css}: ${resolve(mark.attrs.color)}` }, 0]
    },
  })

/**
 * Only what the board stores and the canvas draws: paragraphs, bulleted and numbered lists, and the eight
 * marks; a document (`blocks`) adds headings 1–3, to-dos, quotes and dividers. No code blocks or line breaks, so
 * nothing typed here looks different once drawn.
 */
export function boardTextExtensions(resolve: (c: string) => string, onLinkKey: () => void, blocks = false): AnyExtension[] {
  return [
    ...(blocks ? [TaskList, TaskItem.configure({ nested: true })] : []),
    StarterKit.configure({
      heading: blocks ? { levels: [1, 2, 3] } : false,
      blockquote: blocks ? {} : false,
      codeBlock: false,
      horizontalRule: blocks ? {} : false,
      hardBreak: false,
      dropcursor: false,
      gapcursor: false,
      trailingNode: false,
      link: { openOnClick: false, autolink: true, isAllowedUri: (url) => SAFE_LINK.test(url) },
    }),
    colorMark('color', 'color', resolve),
    colorMark('highlight', 'background-color', resolve),
    Extension.create({
      name: 'boardLinkKey',
      addKeyboardShortcuts: () => ({
        'Mod-k': () => {
          onLinkKey()
          return true
        },
      }),
    }),
  ]
}
