import { theme } from 'antd'
import { VisualEditor } from '@/modules/notes/components/visual/VisualEditor'
import type { Block, BlockDocument } from '@/modules/notes/lib/blocks'

function parse(json: string | null | undefined): Block[] {
  if (!json) return []
  try {
    return (JSON.parse(json) as BlockDocument).blocks ?? []
  } catch {
    return []
  }
}

const toDocument = (blocks: Block[]): string | null =>
  blocks.length === 0 ? null : JSON.stringify({ version: 1, blocks } satisfies BlockDocument)

interface RichTextEditorProps {
  /** Changing it resets the editor to `value`. */
  docId: string
  value: string | null | undefined
  editable?: boolean
  onChange?: (json: string | null) => void
  minHeight?: number
}

/** The Notes block editor for an item's text (description, criteria, comments), stored as a block document. */
export function RichTextEditor({ docId, value, editable = true, onChange, minHeight = 120 }: RichTextEditorProps) {
  const { token } = theme.useToken()
  return (
    <div
      className={editable ? 'cursor-text rounded-lg px-2 py-1' : undefined}
      style={editable ? { border: `1px solid ${token.colorBorder}`, minHeight } : undefined}
      // The editor is as tall as its text; a click anywhere in the box focuses it.
      onClick={(e) => {
        if (editable && !(e.target as HTMLElement).closest('.ProseMirror'))
          e.currentTarget.querySelector<HTMLElement>('.ProseMirror')?.focus()
      }}
    >
      <VisualEditor
        docId={docId}
        initialContent={parse(value)}
        pages={[]}
        editable={editable}
        onOpenPage={() => undefined}
        onChange={(blocks) => onChange?.(toDocument(blocks))}
      />
    </div>
  )
}
