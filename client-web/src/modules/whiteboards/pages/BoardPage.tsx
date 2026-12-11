import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Dropdown, Result, Spin, Tooltip, Typography, theme } from 'antd'
import { ArrowLeftOutlined, RedoOutlined, UndoOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { Engine, type EditorFrame } from '../engine/Engine'
import type { EngineHost, EngineState } from '../engine/host'
import { inkOn, linkOn } from '../engine/items/drawText'
import type { BoardItem } from '../engine/model'
import { itemType } from '../engine/registry'
import type { RichText } from '../engine/text'
import type { Align } from '../engine/textLayout'
import { boardColor } from '../lib/palette'
import type { BoardDto } from '../models'
import { uploadPicture } from '../services/whiteboards.service'
import { useBoard, useRenameBoard } from '../hooks/useWhiteboards'
import { useAutosave, type SaveStatus } from '../hooks/useAutosave'
import { BoardToolbar } from '../components/BoardToolbar'
import { RichTextEditor } from '../components/text/RichTextEditor'
import { FrameTitleInput } from '../components/FrameTitleInput'
import type { Rect } from '../engine/geometry'
import { frameTitle } from '../engine/items/frame'

const PICTURE_EVERY = 60_000
const PICTURE_MAX_BYTES = 5 * 1024 * 1024

export function BoardPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const { data, isLoading, error } = useBoard(id)
  if (isLoading) return <Spin className="m-auto block" />
  if (error || !data) return <Result status="404" title={t('whiteboards.board.notFound')} extra={<Link to="/whiteboards">{t('whiteboards.board.back')}</Link>} />
  return <BoardEditor key={data.id} board={data} />
}

function BoardEditor({ board }: { board: BoardDto }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { token } = theme.useToken()
  const { isDark } = usePreferences()
  const rename = useRenameBoard()
  const container = useRef<HTMLDivElement>(null)
  const engine = useRef<Engine | null>(null)
  const dark = useRef(isDark)
  const [state, setState] = useState<EngineState | null>(null)
  const [editing, setEditing] = useState<{ item: BoardItem; frame: EditorFrame; align: Align } | null>(null)
  const [titling, setTitling] = useState<{ id: string; rect: Rect; title: string } | null>(null)
  const [name, setName] = useState(board.name)

  // The picture the web keeps of the board (its thumbnail, what an agent sees): in the light theme, taken when idle
  // after a save, at most once a minute, and when leaving the board with one pending.
  const savedVersion = useRef(board.version)
  const lastPicture = useRef(0)
  const pictureDue = useRef(0)
  const lightHost = useRef<EngineHost | null>(null)
  const takePicture = useCallback(async () => {
    window.clearTimeout(pictureDue.current)
    pictureDue.current = 0
    const picture = engine.current && lightHost.current && engine.current.picture(lightHost.current)
    if (!picture) return
    lastPicture.current = Date.now()
    try {
      const png = await new Promise<Blob | null>((resolve) => picture.canvas.toBlob(resolve, 'image/png'))
      if (png && png.size <= PICTURE_MAX_BYTES) await uploadPicture(board.id, png, savedVersion.current, picture.region)
    } catch {
      // A missing picture only makes the thumbnail older; the next save tries again.
    }
  }, [board.id])
  const onSaved = useCallback(
    (version: number) => {
      savedVersion.current = version
      window.clearTimeout(pictureDue.current)
      const wait = Math.max(3000, lastPicture.current + PICTURE_EVERY - Date.now())
      pictureDue.current = window.setTimeout(() => requestIdleCallback(() => void takePicture(), { timeout: 5000 }), wait)
    },
    [takePicture],
  )
  useEffect(() => () => void (pictureDue.current && takePicture()), [takePicture])

  const read = useCallback(() => engine.current?.getDocument() ?? null, [])
  const { status, changed } = useAutosave(board.id, board.version, read, true, onSaved)
  const onChange = useRef(changed)
  useEffect(() => {
    onChange.current = changed
  }, [changed])

  useEffect(() => {
    const host: EngineHost = {
      color: (c) => boardColor(c, dark.current),
      fontFamily: token.fontFamily,
      onChange: () => onChange.current(),
      onStateChange: setState,
      onEditText: (item) => {
        const frame = created.editorFrame(item.id)
        if (!frame) return
        created.setEditing(item.id)
        setEditing({ item, frame, align: frame.align })
      },
      onEditTitle: (item) => {
        const rect = created.titleFrame(item.id)
        if (rect) setTitling({ id: item.id, rect, title: frameTitle(item) })
      },
    }
    lightHost.current = { ...host, color: (c) => boardColor(c, false) }
    const created = new Engine(container.current!, host, board.document)
    engine.current = created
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

  const resolve = useCallback((c: string) => boardColor(c, isDark), [isDark])

  const finishEdit = useCallback((text: RichText) => {
    const e = engine.current
    if (!e || !editing) return
    setEditing(null)
    e.setEditing(null)
    e.setText(editing.item.id, text)
    e.select([editing.item.id])
    e.focus()
  }, [editing])

  const e = engine.current
  return (
    <div className="-m-6 flex h-[calc(100dvh-64px)] flex-col">
      <div className="flex shrink-0 items-center gap-2 px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Tooltip title={t('whiteboards.board.back')}>
          <Link to="/whiteboards">
            <Button type="text" icon={<ArrowLeftOutlined />} aria-label={t('whiteboards.board.back')} />
          </Link>
        </Tooltip>
        <Typography.Text strong className="min-w-0 truncate" editable={{ onChange: (v) => void saveName(v), maxLength: 100 }}>
          {name}
        </Typography.Text>
        <SaveLabel status={status} />
        <div className="ml-auto flex items-center gap-1">
          <Tooltip title={t('whiteboards.board.undo')}>
            <Button type="text" icon={<UndoOutlined />} aria-label={t('whiteboards.board.undo')} disabled={!state?.canUndo} onClick={() => e?.undo()} />
          </Tooltip>
          <Tooltip title={t('whiteboards.board.redo')}>
            <Button type="text" icon={<RedoOutlined />} aria-label={t('whiteboards.board.redo')} disabled={!state?.canRedo} onClick={() => e?.redo()} />
          </Tooltip>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'in', label: t('whiteboards.board.zoomIn'), extra: '+', onClick: () => e?.zoomBy(1.25) },
                { key: 'out', label: t('whiteboards.board.zoomOut'), extra: '-', onClick: () => e?.zoomBy(0.8) },
                { key: '100', label: t('whiteboards.board.zoom100'), extra: '0', onClick: () => e?.zoomTo(1) },
                { key: 'fit', label: t('whiteboards.board.zoomFit'), extra: '1', onClick: () => e?.fit() },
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
          onTool={(tool) => {
            e?.setTool(tool)
            e?.focus()
          }}
          onShape={(shape) => {
            e?.setTool('shape', { shape: shape.name, size: shape.size, style: shape.style })
            e?.focus()
          }}
        />
        {titling && (
          <FrameTitleInput
            rect={titling.rect}
            initial={titling.title}
            onDone={(title) => {
              setTitling(null)
              if (title !== null) e?.setTitle(titling.id, title)
              e?.focus()
            }}
          />
        )}
        {editing && (
          <RichTextEditor
            frame={editing.frame}
            initial={editing.item.data[itemType(editing.item.type).textKey ?? 'text'] as RichText | undefined}
            align={editing.align}
            ink={inkOn(resolve, fillOf(editing.item))}
            link={linkOn(resolve, inkOn(resolve, fillOf(editing.item)))}
            resolve={resolve}
            onAlign={(align) => {
              e?.setStyle(editing.item.id, 'align', align)
              setEditing({ ...editing, align })
            }}
            onDone={finishEdit}
          />
        )}
      </div>
    </div>
  )
}

/** The fill an item's text sits on: its own, or its type's default. */
const fillOf = (item: BoardItem): string => {
  const fill = item.data.style?.fill
  if (fill === 'none') return 'canvas'
  return fill ?? (item.type === 'sticky' ? 'yellow' : 'canvas')
}

function SaveLabel({ status }: { status: SaveStatus }) {
  const { t } = useTranslation()
  return (
    <Typography.Text type={status === 'error' || status === 'conflict' ? 'danger' : 'secondary'} className="shrink-0 text-xs">
      {t(`whiteboards.save.${status}`)}
    </Typography.Text>
  )
}
