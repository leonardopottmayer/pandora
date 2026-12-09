import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Dropdown, Input, Result, Spin, Tooltip, Typography, theme } from 'antd'
import { ArrowLeftOutlined, BlockOutlined, CompassOutlined, EllipsisOutlined, PlayCircleOutlined, RedoOutlined, UndoOutlined } from '@ant-design/icons'
import { fetchBlob } from '@/lib/api/blob'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { toErrorMessage } from '@/lib/api/envelope'
import { Engine } from '../engine/Engine'
import type { TreeLayout } from '../engine/tree'
import { pngScale, renderCanvas } from '../engine/export/export'
import type { EngineHost, EngineState, ToolName } from '../engine/host'
import { inkOn, linkOn } from '../engine/items/drawText'
import { sectionText } from '../engine/items/shape/shape'
import { isVertical, lanesOf } from '../engine/items/swimlane/swimlane'
import type { BoardDocument, BoardItem, RichText } from '../engine/model'
import { itemType, MAIN_SLOT, stylesOf, textKeyOf, type StyleKey } from '../engine/registry'
import { alignOf } from '../engine/textLayout'
import { FRAME_PRESETS } from '../engine/items/frame/frame'
import { generateBoard } from '../engine/testing/generateBoard'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import '@fontsource/caveat/400.css'
import type { BoardDto } from '../models'
import { IMAGES, uploadImage, uploadPicture } from '../services/whiteboards.service'
import { useBoard, useRenameBoard, useSaveAsTemplate } from '../hooks/useWhiteboards'
import { useAutosave, type SaveStatus } from '../hooks/useAutosave'
import { BoardNameModal } from '../components/BoardNameModal'
import { BoardToolbar } from '../components/BoardToolbar'
import { ExportDialog } from '../components/ExportDialog'
import { FramesPanel } from '../components/FramesPanel'
import { PresentOverlay } from '../components/PresentOverlay'
import { ShortcutsDialog } from '../components/ShortcutsDialog'
import { StylePanel } from '../components/StylePanel'
import { RichTextEditor } from '../components/text/RichTextEditor'

interface View {
  state: EngineState
  selected: BoardItem[]
  /** The selection with groups replaced by their members: what the style panel styles. */
  styled: BoardItem[]
  editing: { item: BoardItem; slot: string; frame: NonNullable<ReturnType<Engine['editorFrame']>>; treeKeys: { child: boolean; sibling: boolean } } | null
  /** One tree root selected: its layout (W3). */
  treeLayout: TreeLayout | null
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
  const editingId = useRef<{ id: string; slot: string } | null>(null)
  const [view, setView] = useState<View | null>(null)
  const [name, setName] = useState(board.name)
  const [shortcuts, setShortcuts] = useState(false)
  const [minimap, setMinimap] = useState(() => localStorage.getItem(MINIMAP_KEY) !== 'off')
  const [titling, setTitling] = useState<{ id: string; lane?: number; title: string; rect: NonNullable<ReturnType<Engine['titleFrame']>> } | null>(null)
  const [exporting, setExporting] = useState(false)
  const [templating, setTemplating] = useState(false)
  const [framesOpen, setFramesOpen] = useState(false)
  const [frames, setFrames] = useState<BoardItem[]>([])
  const [presenting, setPresenting] = useState<string[] | null>(null)
  const [framePreset, setFramePreset] = useState<string | null>(null)
  // The board's background, initial view (W1 D4) and line jumps (W2 D4), as the engine last said.
  const [settings, setSettings] = useState(() => (board.document as { board?: { background?: string; view?: object; lineJumps?: boolean } }).board ?? {})
  const stage = useRef<HTMLDivElement>(null)
  const saveAsTemplate = useSaveAsTemplate()
  // The board in the light theme, for exports and pictures: they look the same whoever makes them (spec Q6).
  const lightHost = useRef<EngineHost | null>(null)
  // The engine and that host once created, for what renders with them (the export dialog, present mode).
  const [live, setLive] = useState<{ engine: Engine; light: EngineHost } | null>(null)

  // The picture the web keeps of the board (spec Q6 D1): taken when idle after a save, at most once a minute, and
  // when leaving the board with one pending.
  const savedVersion = useRef(board.version)
  const lastPicture = useRef(0)
  const pictureDue = useRef(0)
  const takePicture = useCallback(async () => {
    window.clearTimeout(pictureDue.current)
    pictureDue.current = 0
    const source = engine.current && lightHost.current && engine.current.exportSource('board', lightHost.current)
    if (!source || bench) return
    lastPicture.current = Date.now()
    try {
      const canvas = await renderCanvas(source, pngScale(source.region, 1, 2048), false, 'preview')
      const png = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/png'))
      if (png && png.size <= 5 * 1024 * 1024) await uploadPicture(board.id, png, savedVersion.current, source.region)
    } catch {
      // A missing picture only makes an agent's view older; the next save tries again.
    }
  }, [board.id, bench])
  const schedulePicture = useCallback(() => {
    window.clearTimeout(pictureDue.current)
    const wait = Math.max(3000, lastPicture.current + 60_000 - Date.now())
    pictureDue.current = window.setTimeout(() => requestIdleCallback(() => void takePicture(), { timeout: 5000 }), wait)
  }, [takePicture])
  const onSaved = useCallback((version: number) => {
    savedVersion.current = version
    schedulePicture()
  }, [schedulePicture])

  const read = useCallback(() => engine.current?.getDocument() ?? null, [])
  const { status, changed } = useAutosave(board.id, board.version, read, !bench, onSaved)
  const onChange = useRef(changed)
  useEffect(() => {
    onChange.current = changed
  }, [changed])

  useEffect(() => {
    // A board without a picture of its current version (new, or changed by an agent) gets one soon after it opens.
    if (!bench && board.pictureVersion !== board.version) schedulePicture()
    return () => {
      if (pictureDue.current) void takePicture()
    }
    // Once per open board.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    let created: Engine | null = null
    // What the panels show, read from the engine whenever it reports a change.
    const publish = (state: EngineState) => {
      if (!created) return
      const e = created
      const at = editingId.current
      const item = at ? e.item(at.id) : undefined
      const frame = at ? e.editorFrame(at.id, at.slot) : null
      setView({
        state,
        selected: state.selection.map((sid) => e.item(sid)).filter((i): i is BoardItem => !!i),
        styled: e.styledItems(),
        editing: at && item && frame ? { item, slot: at.slot, frame, treeKeys: e.treeKeys(item.id) } : null,
        treeLayout: e.treeLayout(),
      })
    }
    const host: EngineHost = {
      color: (c) => boardColor(c, dark.current),
      fontFamily: token.fontFamily,
      onChange: () => {
        onChange.current()
        if (created) {
          setFrames(created.frames())
          setSettings(created.boardSettings())
        }
      },
      onStateChange: publish,
      openLink: (href) => window.open(href, '_blank', 'noopener,noreferrer'),
      onShortcuts: () => setShortcuts(true),
      onEditTitle: (item, lane) => {
        const rect = created?.titleFrame(item.id, lane)
        const title = lane === undefined ? item.title : lanesOf(item)[lane]?.title
        if (rect) setTitling({ id: item.id, lane, title: typeof title === 'string' ? title : '', rect })
      },
      image: async (imageId, size) =>
        bench ? benchBitmap(imageId) : createImageBitmap(await fetchBlob(`${IMAGES}/${imageId}${size === 'preview' ? '/preview' : ''}`)),
      uploadImage: async (file, onProgress) => {
        try {
          return await uploadImage(file, board.id, onProgress)
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.images.uploadError', { name: file.name })))
          return null
        }
      },
      onEditText: (item, slot) => {
        editingId.current = { id: item.id, slot }
        created?.setEditing(item.id, slot)
        created?.select([item.id])
      },
    }
    lightHost.current = { ...host, color: (c) => boardColor(c, false) }
    const document: BoardDocument = bench ? generateBoard(bench) : board.document
    const started = performance.now()
    created = new Engine(container.current!, host, document)
    if (bench) {
      console.info(`[whiteboards] ${bench} items opened in ${Math.round(performance.now() - started)} ms`)
      // For the budget scripts (dev only, like the bench board): they find items on screen through it.
      Object.assign(window, { __board: created })
    }
    engine.current = created
    setFrames(created.frames())
    setLive({ engine: created, light: lightHost.current })
    created.select([])
    created.focus()
    // The handwriting font (W1 D6) loads on its own: measure and draw again once it has.
    void window.document.fonts?.load('16px Caveat').then(() => created?.redraw())
    return () => created.destroy()
    // The engine lives as long as the board is open; the board's key remounts this for another board.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    engine.current?.setMinimap(minimap && !presenting)
    localStorage.setItem(MINIMAP_KEY, minimap ? 'on' : 'off')
  }, [minimap, presenting])

  // Present mode lives as long as full screen does: Esc or the browser's own exit end both.
  useEffect(() => {
    if (!presenting) return
    const onFullscreen = () => !document.fullscreenElement && setPresenting(null)
    document.addEventListener('fullscreenchange', onFullscreen)
    return () => document.removeEventListener('fullscreenchange', onFullscreen)
  }, [presenting])

  function present() {
    const e = engine.current
    const ids = e?.frames().map((f) => f.id) ?? []
    if (!e || !ids.length) return
    e.select([])
    setFramesOpen(false)
    setPresenting(ids)
    void stage.current?.requestFullscreen?.().catch(() => {})
  }

  function stopPresenting() {
    if (document.fullscreenElement) void document.exitFullscreen()
    setPresenting(null)
    engine.current?.fit()
    engine.current?.focus()
  }

  // Ctrl+Shift+E exports, Ctrl+Enter presents; not while typing in a field or the text editor.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const typing = e.target instanceof HTMLElement && (e.target.isContentEditable || /^(INPUT|TEXTAREA)$/.test(e.target.tagName))
      if (typing || presenting || !(e.ctrlKey || e.metaKey)) return
      if (e.shiftKey && e.key.toLowerCase() === 'e') {
        e.preventDefault()
        setExporting(true)
      } else if (e.key === 'Enter' && !e.shiftKey) {
        e.preventDefault()
        present()
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  async function submitTemplate(templateName: string) {
    try {
      await saveAsTemplate.mutateAsync({ id: board.id, name: templateName })
      message.success(t('whiteboards.templates.saved'))
      setTemplating(false)
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.boards.saveError')))
    }
  }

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

  // Keys typed between two tree nodes' editors (W3 D6): kept for the new one; null when not between them.
  const gap = useRef<string | null>(null)
  const gapTurn = useRef(0)
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (gap.current === null || e.ctrlKey || e.metaKey || e.altKey) return
      e.preventDefault()
      e.stopPropagation()
      if (e.key.length === 1) gap.current += e.key
      else if ((e.key === 'Tab' || e.key === 'Enter') && !e.shiftKey) gap.current += e.key === 'Tab' ? '\t' : '\n'
    }
    window.addEventListener('keydown', onKey, true)
    return () => window.removeEventListener('keydown', onKey, true)
  }, [])

  function finishEdit(text: RichText, next?: 'child' | 'sibling') {
    const e = engine.current
    const at = editingId.current
    if (!e || !at) return
    const { id, slot } = at
    editingId.current = null
    e.setText(id, text, slot)
    e.setEditing(null)
    e.select([id])
    e.focus()
    // Tab or Enter in a tree node goes on to the next node (W3 D6), once the key has left the closing editor; what is
    // typed meanwhile goes into the new node, not to the board's shortcuts.
    if (next) {
      gap.current ??= ''
      const turn = ++gapTurn.current
      setTimeout(() => {
        e.addTreeNode(id, next)
        // No new editor after all (the node could not be added): the keys go back to the board.
        setTimeout(() => turn === gapTurn.current && (gap.current = null), 1000)
      })
    }
  }

  const state = view?.state
  const selected = useMemo(() => view?.selected ?? [], [view])
  const styled = useMemo(() => view?.styled ?? [], [view])
  const editing = view?.editing
  // A connector's label sits on the board: no fill of its own, no alignment.
  const labelOnly = !!editing && !stylesOf(editing.item).includes('align')
  const styles = useMemo(() => {
    const lists = styled.map(stylesOf)
    return lists.length ? lists[0].filter((s) => lists.every((l) => l.includes(s))) : []
  }, [styled])
  // Style fields, and those a type keeps at the top of the item (a connector's routing).
  const styleValues = { ...(styled[0] ?? {}), ...((styled[0]?.style ?? {}) as object) } as Partial<Record<StyleKey, string | number>>
  // Ready sizes (W1): sticky notes', or one frame's presets.
  const sizeKind =
    styled.length && styled.every((i) => i.type === 'sticky') ? 'sticky'
      : selected.length === 1 && itemType(selected[0].type).container === 'frame' && !selected[0].locked ? 'frame'
        : null

  const treeLayout = view?.treeLayout
  // One swimlane selected: its lane and direction actions (spec Q7 D2).
  const pool = selected.length === 1 && itemType(selected[0].type).container === 'pool' ? selected[0] : null
  function poolAction(action: 'direction' | 'add' | 'remove') {
    if (!pool) return
    const lanes = lanesOf(pool)
    if (action === 'direction') engine.current?.setPool(pool.id, { direction: isVertical(pool) ? 'horizontal' : 'vertical' })
    else if (action === 'remove') engine.current?.setPool(pool.id, { lanes: lanes.slice(0, -1) })
    else {
      const size = lanes.reduce((sum, l) => sum + l.size, 0) / lanes.length
      engine.current?.setPool(pool.id, { lanes: [...lanes, { title: `Lane ${lanes.length + 1}`, size }] })
    }
  }

  function finishTitle(value: string | null) {
    const e = engine.current
    if (e && titling && value !== null) e.setTitle(titling.id, value.trim().slice(0, 200) || titling.title, titling.lane)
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
        {board.kind === 'template' && <Typography.Text type="secondary" className="shrink-0 text-xs">{t('whiteboards.templates.editing')}</Typography.Text>}
        <div className="ml-auto flex items-center gap-1">
          <Tooltip title={frames.length ? t('whiteboards.present.start') : t('whiteboards.present.noFrames')}>
            <Button type="text" icon={<PlayCircleOutlined />} aria-label={t('whiteboards.present.start')} disabled={!frames.length} onClick={present} />
          </Tooltip>
          <Tooltip title={t('whiteboards.frames.title')}>
            <Button
              type={framesOpen ? 'primary' : 'text'}
              icon={<BlockOutlined />}
              aria-label={t('whiteboards.frames.title')}
              aria-pressed={framesOpen}
              onClick={() => setFramesOpen((o) => !o)}
            />
          </Tooltip>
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
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                {
                  key: 'background',
                  label: t('whiteboards.board.background'),
                  children: ['none', ...PALETTE_NAMES].map((color) => ({
                    key: `bg-${color}`,
                    label: color === 'none' ? t('whiteboards.board.backgroundTheme') : t(`whiteboards.colors.${color}`),
                    icon: <span className="inline-block h-3 w-3 rounded-full" style={{ background: color === 'none' ? token.colorBgContainer : boardColor(color, isDark), border: `1px solid ${token.colorBorder}` }} />,
                  })),
                },
                { key: 'view', label: t('whiteboards.board.setView'), onClick: () => engine.current?.setInitialView(true) },
                { key: 'clearView', label: t('whiteboards.board.clearView'), disabled: !settings.view, onClick: () => engine.current?.setInitialView(false) },
                {
                  key: 'lineJumps',
                  label: t(settings.lineJumps ? 'whiteboards.board.lineJumpsOff' : 'whiteboards.board.lineJumpsOn'),
                  onClick: () => engine.current?.setLineJumps(!settings.lineJumps),
                },
                { type: 'divider' as const },
                { key: 'export', label: t('whiteboards.export.title'), extra: 'Ctrl+Shift+E', onClick: () => setExporting(true) },
                { key: 'template', label: t('whiteboards.templates.saveAs'), disabled: !!bench, onClick: () => setTemplating(true) },
              ],
              // A background color picked in the submenu (W1 D4).
              onClick: ({ key }) => {
                if (key.startsWith('bg-')) engine.current?.setBackground(key.slice(3))
              },
            }}
          >
            <Button type="text" icon={<EllipsisOutlined />} aria-label={t('whiteboards.board.more')} />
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

      <div ref={stage} className="relative min-h-0 flex-1 overflow-hidden">
        <div ref={container} className="absolute inset-0" aria-label={t('whiteboards.board.canvas')} role="application" />
        {presenting && live && (
          <PresentOverlay
            engine={live.engine}
            frames={presenting}
            onExit={stopPresenting}
            openLink={(href) => window.open(href, '_blank', 'noopener,noreferrer')}
          />
        )}
        {!presenting && (
        <>
        <BoardToolbar
          tool={state?.tool ?? 'select'}
          shape={state?.shape ?? 'basic.rectangle'}
          onTool={(tool: ToolName, shape?: string) => {
            engine.current?.setTool(tool, shape)
            engine.current?.focus()
          }}
          onShortcuts={() => setShortcuts(true)}
          onImages={(files) => {
            engine.current?.uploadImages(files)
            engine.current?.focus()
          }}
          framePreset={framePreset}
          onFramePreset={(key) => {
            setFramePreset(key)
            engine.current?.setFramePreset(FRAME_PRESETS.find((p) => p.key === key) ?? null)
            engine.current?.focus()
          }}
        />
        <Tooltip title={t(minimap ? 'whiteboards.board.hideMinimap' : 'whiteboards.board.showMinimap')} placement="left">
          <Button
            className="!absolute bottom-4 right-4 z-10"
            icon={<CompassOutlined />}
            type={minimap ? 'primary' : 'default'}
            aria-label={t(minimap ? 'whiteboards.board.hideMinimap' : 'whiteboards.board.showMinimap')}
            aria-pressed={minimap}
            onClick={() => setMinimap((on) => !on)}
          />
        </Tooltip>
        {framesOpen && (
          <FramesPanel
            frames={frames}
            onOrder={(ids) => engine.current?.setFrameOrder(ids)}
            onShow={(frameId) => {
              engine.current?.showFrame(frameId)
              engine.current?.select([frameId])
            }}
            onRename={(frameId, title) => engine.current?.setTitle(frameId, title.slice(0, 200))}
            onClose={() => setFramesOpen(false)}
          />
        )}
        {state?.tool === 'pen' && (
          <StylePanel
            tool
            rect={{ x: 0, y: 100, w: 0, h: 0 }}
            styles={['stroke', 'strokeWidth']}
            values={state.pen}
            isDark={isDark}
            onStyle={(key, value) => engine.current?.setPen(key as 'stroke' | 'strokeWidth', String(value))}
            onFront={noop}
            onBack={noop}
            onForward={noop}
            onBackward={noop}
            count={0}
            hasGroup={false}
            onArrange={noop}
            onGroup={noop}
            onUngroup={noop}
            onDelete={noop}
          />
        )}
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
            pool={pool ? { lanes: lanesOf(pool).length, onAction: poolAction } : undefined}
            locked={state.locked}
            onLock={() => engine.current?.toggleLock()}
            canPasteStyle={state.canPasteStyle}
            onCopyStyle={() => engine.current?.copyStyle()}
            onPasteStyle={() => engine.current?.pasteStyle()}
            onSwapEnds={styled.length && styled.every((i) => itemType(i.type).ends) ? () => engine.current?.swapEnds() : undefined}
            icons={
              styled.length && styled.every((i) => i.type === 'icon')
                ? { onBrandColor: styled.some((i) => String(i.icon).startsWith('simple:')) ? () => engine.current?.resetBrandColors() : undefined }
                : undefined
            }
            onResetPath={styled.some((i) => Array.isArray(i.waypoints)) ? () => engine.current?.resetPath() : undefined}
            sizes={sizeKind ? { kind: sizeKind, onSize: (w, h) => engine.current?.resizeSelection(w, h) } : undefined}
            tree={treeLayout ? { layout: treeLayout, onLayout: (layout) => engine.current?.setTreeLayout(layout) } : undefined}
          />
        )}
        {editing && (
          <RichTextEditor
            key={`${editing.item.id}:${editing.slot}`}
            frame={editing.frame}
            initial={
              (editing.slot === MAIN_SLOT ? editing.item[textKeyOf(editing.item)] : sectionText(editing.item, editing.slot)) as RichText | undefined
            }
            fontSize={editing.frame.size}
            fontFamily={editing.frame.family}
            align={editing.slot === MAIN_SLOT ? alignOf(editing.item.style) : 'left'}
            ink={inkOn(resolve, fillOf(editing.item))}
            link={linkOn(resolve, inkOn(resolve, fillOf(editing.item)))}
            resolve={resolve}
            onAlign={labelOnly ? undefined : (align) => engine.current?.setStyle('align', align)}
            treeKeys={editing.slot === MAIN_SLOT ? editing.treeKeys : undefined}
            typed={() => {
              // The text up to a Tab or Enter typed meanwhile; what follows waits for the node after.
              const keys = gap.current ?? ''
              const at = keys.search(/[\t\n]/)
              gap.current = at < 0 ? null : keys.slice(at + 1)
              return at < 0 ? { text: keys } : { text: keys.slice(0, at), next: keys[at] === '\t' ? 'child' : 'sibling' }
            }}
            onDone={finishEdit}
          />
        )}
        </>
        )}
      </div>
      <ExportDialog
        open={exporting}
        engine={live?.engine ?? null}
        host={live?.light ?? null}
        boardName={name}
        onClose={() => {
          setExporting(false)
          engine.current?.focus()
        }}
      />
      <BoardNameModal
        open={templating}
        title={t('whiteboards.templates.saveAs')}
        initialName={name}
        saving={saveAsTemplate.isPending}
        onSubmit={(templateName) => void submitTemplate(templateName)}
        onClose={() => setTemplating(false)}
      />
    </div>
  )
}

const MINIMAP_KEY = 'whiteboards.minimap'
const noop = () => {}

/** A stand-in image for the bench board (spec §6): a colored card, no upload needed. */
function benchBitmap(id: string): Promise<ImageBitmap> {
  const canvas = new OffscreenCanvas(512, 384)
  const ctx = canvas.getContext('2d')!
  let hash = 0
  for (const c of id) hash = (hash * 31 + c.charCodeAt(0)) | 0
  ctx.fillStyle = `hsl(${Math.abs(hash) % 360} 60% 60%)`
  ctx.fillRect(0, 0, 512, 384)
  ctx.fillStyle = 'rgba(255, 255, 255, 0.6)'
  ctx.beginPath()
  ctx.arc(256, 192, 120, 0, Math.PI * 2)
  ctx.fill()
  return createImageBitmap(canvas)
}

/** The fill an item's text sits on: its own, or its type's default. */
const fillOf = (item: BoardItem): string => {
  const fill = (item.style as { fill?: string } | undefined)?.fill
  // An icon's label sits under it, on the board (W4).
  if (fill === 'none' || item.type === 'icon') return 'canvas'
  return fill ?? (item.type === 'sticky' ? 'yellow' : stylesOf(item).includes('fill') ? 'white' : 'canvas')
}

function SaveLabel({ status }: { status: SaveStatus | null }) {
  const { t } = useTranslation()
  if (!status) return <Typography.Text type="warning" className="text-xs">{t('whiteboards.board.bench')}</Typography.Text>
  return (
    <Typography.Text type={status === 'error' || status === 'conflict' ? 'danger' : 'secondary'} className="shrink-0 text-xs">
      {t(`whiteboards.save.${status}`)}
    </Typography.Text>
  )
}
