import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Dropdown, Input, Result, Spin, Tooltip, Typography, theme } from 'antd'
import { ArrowLeftOutlined, RedoOutlined, UndoOutlined } from '@ant-design/icons'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { toErrorMessage } from '@/lib/api/envelope'
import { Engine } from '../engine/Engine'
import type { EngineHost, EngineState, ToolName } from '../engine/host'
import { inkOn, linkOn } from '../engine/items/drawText'
import type { BoardDocument, BoardItem, RichText } from '../engine/model'
import { itemType, textKeyOf, type StyleKey } from '../engine/registry'
import { alignOf, fontSizeOf } from '../engine/textLayout'
import { generateBoard } from '../engine/testing/generateBoard'
import { boardColor } from '../lib/palette'
import type { BoardDto } from '../models'
import { useBoard, useRenameBoard } from '../hooks/useWhiteboards'
import { useAutosave, type SaveStatus } from '../hooks/useAutosave'
import { BoardToolbar } from '../components/BoardToolbar'
import { ShortcutsDialog } from '../components/ShortcutsDialog'
import { StylePanel } from '../components/StylePanel'
import { RichTextEditor } from '../components/text/RichTextEditor'

interface View {
  state: EngineState
  selected: BoardItem[]
  /** The selection with groups replaced by their members: what the style panel styles. */
  styled: BoardItem[]
  editing: { item: BoardItem; frame: NonNullable<ReturnType<Engine['editorFrame']>> } | null
}

export function BoardPage() {
  const { id = '' } = useParams()
  const [params] = useSearchParams()
  const { t } = useTranslation()
  const { data, isLoading, error } = useBoard(id)
  // A generated board to measure the budgets (spec §6); development only, never saved.
  const bench = import.meta.env.DEV ? Number(params.get('bench')) || 0 : 0

  if (isLoading) return <Spin className="m-auto block" />
  if (error || !data) return <Result status="404" title={t('whiteboards.board.notFound')} extra={<Link to="/whiteboards">{t('whiteboards.board.back')}</Link>} />
  return <BoardEditor key={data.id} board={data} bench={bench} />
}

function BoardEditor({ board, bench }: { board: BoardDto; bench: number }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { token } = theme.useToken()
  const { isDark } = usePreferences()
  const rename = useRenameBoard()
  const container = useRef<HTMLDivElement>(null)
  const engine = useRef<Engine | null>(null)
  const dark = useRef(isDark)
  const resolve = useCallback((c: string) => boardColor(c, isDark), [isDark])
  const editingId = useRef<string | null>(null)
  const [view, setView] = useState<View | null>(null)
  const [name, setName] = useState(board.name)
  const [shortcuts, setShortcuts] = useState(false)
  const [titling, setTitling] = useState<{ id: string; title: string; rect: NonNullable<ReturnType<Engine['titleFrame']>> } | null>(null)

  const read = useCallback(() => engine.current?.getDocument() ?? null, [])
  const { status, changed } = useAutosave(board.id, board.version, read, !bench)
  const onChange = useRef(changed)
  useEffect(() => {
    onChange.current = changed
  }, [changed])

  useEffect(() => {
    let created: Engine | null = null
    // What the panels show, read from the engine whenever it reports a change.
    const publish = (state: EngineState) => {
      if (!created) return
      const e = created
      const id = editingId.current
      const item = id ? e.item(id) : undefined
      const frame = id ? e.editorFrame(id) : null
      setView({
        state,
        selected: state.selection.map((sid) => e.item(sid)).filter((i): i is BoardItem => !!i),
        styled: e.styledItems(),
        editing: item && frame ? { item, frame } : null,
      })
    }
    const host: EngineHost = {
      color: (c) => boardColor(c, dark.current),
      fontFamily: token.fontFamily,
      onChange: () => onChange.current(),
      onStateChange: publish,
      openLink: (href) => window.open(href, '_blank', 'noopener,noreferrer'),
      onShortcuts: () => setShortcuts(true),
      onEditTitle: (item) => {
        const rect = created?.titleFrame(item.id)
        if (rect) setTitling({ id: item.id, title: typeof item.title === 'string' ? item.title : '', rect })
      },
      onEditText: (item) => {
        editingId.current = item.id
        created?.setEditing(item.id)
        created?.select([item.id])
      },
    }
    const document: BoardDocument = bench ? generateBoard(bench) : board.document
    const started = performance.now()
    created = new Engine(container.current!, host, document)
    if (bench) console.info(`[whiteboards] ${bench} items opened in ${Math.round(performance.now() - started)} ms`)
    engine.current = created
    created.select([])
    created.focus()
    return () => created.destroy()
    // The engine lives as long as the board is open; the board's key remounts this for another board.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    dark.current = isDark
    engine.current?.redraw()
  }, [isDark])

  async function saveName(value: string) {
    const trimmed = value.trim()
    if (!trimmed || trimmed === name) return
    try {
      await rename.mutateAsync({ id: board.id, name: trimmed })
      setName(trimmed)
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.boards.saveError')))
    }
  }

  function finishEdit(text: RichText) {
    const e = engine.current
    const id = editingId.current
    if (!e || !id) return
    editingId.current = null
    e.setText(id, text)
    e.setEditing(null)
    e.select([id])
    e.focus()
  }

  const state = view?.state
  const selected = useMemo(() => view?.selected ?? [], [view])
  const styled = useMemo(() => view?.styled ?? [], [view])
  const editing = view?.editing
  // A connector's label sits on the board: no fill of its own, no alignment.
  const labelOnly = !!editing && !itemType(editing.item.type).styles.includes('align')
  const styles = useMemo(() => {
    const lists = styled.map((i) => itemType(i.type).styles)
    return lists.length ? lists[0].filter((s) => lists.every((l) => l.includes(s))) : []
  }, [styled])
  // Style fields, and those a type keeps at the top of the item (a connector's routing).
  const styleValues = { ...(styled[0] ?? {}), ...((styled[0]?.style ?? {}) as object) } as Partial<Record<StyleKey, string>>

  function finishTitle(value: string | null) {
    const e = engine.current
    if (e && titling && value !== null) e.setTitle(titling.id, value.trim().slice(0, 200) || titling.title)
    setTitling(null)
    e?.focus()
  }

  return (
    <div className="-m-6 flex h-[calc(100dvh-64px)] flex-col">
      <div
        className="flex shrink-0 items-center gap-2 px-3 py-2"
        style={{ borderBottom: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <Tooltip title={t('whiteboards.board.back')}>
          <Link to="/whiteboards">
            <Button type="text" icon={<ArrowLeftOutlined />} aria-label={t('whiteboards.board.back')} />
          </Link>
        </Tooltip>
        <Typography.Text strong className="min-w-0 truncate" editable={{ onChange: (v) => void saveName(v), maxLength: 100 }}>
          {name}
        </Typography.Text>
        <SaveLabel status={bench ? null : status} />
        <div className="ml-auto flex items-center gap-1">
          <Tooltip title={t('whiteboards.board.undo')}>
            <Button type="text" icon={<UndoOutlined />} aria-label={t('whiteboards.board.undo')} disabled={!state?.canUndo} onClick={() => engine.current?.undo()} />
          </Tooltip>
          <Tooltip title={t('whiteboards.board.redo')}>
            <Button type="text" icon={<RedoOutlined />} aria-label={t('whiteboards.board.redo')} disabled={!state?.canRedo} onClick={() => engine.current?.redo()} />
          </Tooltip>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'in', label: t('whiteboards.board.zoomIn'), extra: '+', onClick: () => engine.current?.zoomBy(1.25) },
                { key: 'out', label: t('whiteboards.board.zoomOut'), extra: '-', onClick: () => engine.current?.zoomBy(0.8) },
                { key: '100', label: t('whiteboards.board.zoom100'), extra: '0', onClick: () => engine.current?.zoomTo(1) },
                { key: 'fit', label: t('whiteboards.board.zoomFit'), extra: '1', onClick: () => engine.current?.fit() },
              ],
            }}
          >
            <Button type="text" className="w-16">{Math.round((state?.zoom ?? 1) * 100)}%</Button>
          </Dropdown>
        </div>
      </div>

      {status === 'conflict' && (
        <Alert
          type="warning"
          banner
          message={t('whiteboards.board.conflict')}
          action={<Button size="small" onClick={() => window.location.reload()}>{t('whiteboards.board.reload')}</Button>}
        />
      )}

      <div className="relative min-h-0 flex-1 overflow-hidden">
        <div ref={container} className="absolute inset-0" aria-label={t('whiteboards.board.canvas')} role="application" />
        <BoardToolbar
          tool={state?.tool ?? 'select'}
          shape={state?.shape ?? 'basic.rectangle'}
          onTool={(tool: ToolName, shape?: string) => {
            engine.current?.setTool(tool, shape)
            engine.current?.focus()
          }}
          onShortcuts={() => setShortcuts(true)}
        />
        <ShortcutsDialog
          open={shortcuts}
          onClose={() => {
            setShortcuts(false)
            engine.current?.focus()
          }}
        />
        {titling && (
          <Input
            autoFocus
            size="small"
            maxLength={200}
            aria-label={t('whiteboards.frame.title')}
            defaultValue={titling.title}
            className="!absolute z-10"
            style={{ left: titling.rect.x, top: titling.rect.y - 4, width: Math.max(160, titling.rect.w) }}
            onBlur={(e) => finishTitle(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') finishTitle(e.currentTarget.value)
              if (e.key === 'Escape') finishTitle(null)
            }}
          />
        )}
        {state?.selectionRect && !state.busy && !editing && selected.length > 0 && (
          <StylePanel
            rect={state.selectionRect}
            styles={styles}
            values={styleValues}
            isDark={isDark}
            onStyle={(key, value) => engine.current?.setStyle(key, value)}
            onFront={() => engine.current?.bringToFront()}
            onBack={() => engine.current?.sendToBack()}
            onForward={() => engine.current?.orderStep(true)}
            onBackward={() => engine.current?.orderStep(false)}
            count={selected.length}
            hasGroup={selected.some((i) => itemType(i.type).container === 'group')}
            onArrange={(way) =>
              way === 'horizontal' || way === 'vertical' ? engine.current?.distribute(way) : engine.current?.align(way)
            }
            onGroup={() => engine.current?.group()}
            onUngroup={() => engine.current?.ungroup()}
            onDelete={() => engine.current?.deleteSelection()}
          />
        )}
        {editing && (
          <RichTextEditor
            key={editing.item.id}
            frame={editing.frame}
            initial={editing.item[textKeyOf(editing.item)] as RichText | undefined}
            fontSize={fontSizeOf(editing.item.style)}
            fontFamily={token.fontFamily}
            align={alignOf(editing.item.style)}
            ink={inkOn(resolve, fillOf(editing.item))}
            link={linkOn(resolve, inkOn(resolve, fillOf(editing.item)))}
            resolve={resolve}
            onAlign={labelOnly ? undefined : (align) => engine.current?.setStyle('align', align)}
            onDone={finishEdit}
          />
        )}
      </div>
    </div>
  )
}

/** The fill an item's text sits on: its own, or its type's default. */
const fillOf = (item: BoardItem): string =>
  (item.style as { fill?: string } | undefined)?.fill ??
  (item.type === 'sticky' ? 'yellow' : itemType(item.type).styles.includes('fill') ? 'white' : 'canvas')

function SaveLabel({ status }: { status: SaveStatus | null }) {
  const { t } = useTranslation()
  if (!status) return <Typography.Text type="warning" className="text-xs">{t('whiteboards.board.bench')}</Typography.Text>
  return (
    <Typography.Text type={status === 'error' || status === 'conflict' ? 'danger' : 'secondary'} className="shrink-0 text-xs">
      {t(`whiteboards.save.${status}`)}
    </Typography.Text>
  )
}
