import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Dropdown, Result, Spin, Tooltip, Typography, theme } from 'antd'
import { ArrowLeftOutlined, BlockOutlined, CheckOutlined, CompassOutlined, EllipsisOutlined, HistoryOutlined, PlayCircleOutlined, RedoOutlined, SearchOutlined, UndoOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { LibraryFilePicker } from '@/components/library/LibraryFilePicker'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { Engine, type EditorFrame, type PenMode } from '../engine/Engine'
import type { EngineHost, EngineState } from '../engine/host'
import { inkOn, linkOn } from '../engine/items/drawText'
import type { BoardItem } from '../engine/model'
import { itemType } from '../engine/registry'
import { canBeNode } from '../engine/tree'
import type { RichText } from '../engine/text'
import type { Align } from '../engine/textLayout'
import { boardColor } from '../lib/palette'
import type { BoardDocument } from '../engine/model'
import type { BoardDto, BoardHistoryEntryDto } from '../models'
import { addLibraryImage, getVersion, loadImage, restoreVersion, uploadImage, uploadPicture } from '../services/whiteboards.service'
import { HistoryPanel } from '../components/HistoryPanel'
import { LayersPanel } from '../components/LayersPanel'
import { DbPanel } from '../components/DbPanel'
import { SequencePanel } from '../components/SequencePanel'
import { ChartPanel } from '../components/ChartPanel'
import { RecordsPanel } from '../components/RecordsPanel'
import { SlidesPanel } from '../components/SlidesPanel'
import { JourneyPanel } from '../components/JourneyPanel'
import { StoryMapPanel } from '../components/StoryMapPanel'
import { VersionPreview } from '../components/VersionPreview'
import { useBoard, useRenameBoard, useSaveAsTemplate } from '../hooks/useWhiteboards'
import { BoardNameModal } from '../components/BoardNameModal'
import { ExportDialog } from '../components/ExportDialog'
import { ImportDialog } from '../components/ImportDialog'
import { FindBar } from '../components/FindBar'
import { PresentOverlay } from '../components/PresentOverlay'
import { ShortcutsDialog } from '../components/ShortcutsDialog'
import { useAutosave, type SaveStatus } from '../hooks/useAutosave'
import { BoardToolbar } from '../components/BoardToolbar'
import { RichTextEditor } from '../components/text/RichTextEditor'
import { FrameTitleInput } from '../components/FrameTitleInput'
import type { Rect } from '../engine/geometry'
import { StylePanel, type PanelAction } from '../components/StylePanel'

const PICTURE_EVERY = 60_000
const PICTURE_MAX_BYTES = 5 * 1024 * 1024

export function BoardPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const { data, isLoading, error, refetch } = useBoard(id)
  // Bumped by a restore: the editor opens again on the restored document, with a fresh undo stack.
  const [generation, setGeneration] = useState(0)
  if (isLoading) return <Spin className="m-auto block" />
  if (error || !data) return <Result status="404" title={t('whiteboards.board.notFound')} extra={<Link to="/whiteboards">{t('whiteboards.board.back')}</Link>} />
  const reload = async () => {
    await refetch()
    setGeneration((g) => g + 1)
  }
  return <BoardEditor key={`${data.id}:${generation}`} board={data} onReload={reload} />
}

const noop = () => {}
const MINIMAP_KEY = 'whiteboards.minimap'
/** The board backgrounds offered: the light palette colors, under which the board's own text stays readable. */
const BACKGROUNDS = ['white', 'yellow', 'orange', 'red', 'pink', 'purple', 'blue', 'cyan', 'green', 'lime']

function BoardEditor({ board, onReload }: { board: BoardDto; onReload: () => Promise<void> }) {
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const { isDark } = usePreferences()
  const rename = useRenameBoard()
  const saveTemplate = useSaveAsTemplate()
  const [templating, setTemplating] = useState(false)
  const container = useRef<HTMLDivElement>(null)
  const engine = useRef<Engine | null>(null)
  const dark = useRef(isDark)
  const [state, setState] = useState<EngineState | null>(null)
  const [editing, setEditing] = useState<{ item: BoardItem; frame: EditorFrame; align: Align } | null>(null)
  const [titling, setTitling] = useState<{ id: string; key: string | null; rect: Rect; title: string } | null>(null)
  const [name, setName] = useState(board.name)
  const [historyOpen, setHistoryOpen] = useState(false)
  const [layersOpen, setLayersOpen] = useState(false)
  // The database panel, open while one table or reference is selected.
  const [details, setDetails] = useState(false)
  const [finding, setFinding] = useState(false)
  const [shortcuts, setShortcuts] = useState(false)
  const [pickingImage, setPickingImage] = useState(false)
  const [exporting, setExporting] = useState(false)
  const [importing, setImporting] = useState(false)
  const [presenting, setPresenting] = useState<string[] | null>(null)
  const [, refreshSettings] = useState(0)
  const [pen, setPen] = useState<{ mode: PenMode; color: string }>({ mode: 'pen', color: 'black' })
  const [minimap, setMinimap] = useState(() => localStorage.getItem(MINIMAP_KEY) !== 'off')
  const stage = useRef<HTMLDivElement>(null)
  // The engine and its light-theme host once created, for what renders with them (find, present, export).
  const [live, setLive] = useState<{ engine: Engine; light: EngineHost } | null>(null)
  const [preview, setPreview] = useState<{ entry: BoardHistoryEntryDto; document: BoardDocument } | null>(null)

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
  const { status, changed, saveNow } = useAutosave(board.id, board.version, read, true, onSaved)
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
      onFind: () => setFinding(true),
      onShortcuts: () => setShortcuts(true),
      loadImage,
      uploadImage: (file) => uploadImage(file, board.id),
      onImageError: (file) => message.error(t('whiteboards.images.uploadError', { name: file.name })),
      onEditTitle: (item, key) => {
        const rect = created.titleFrame(item.id, key)
        if (rect) setTitling({ id: item.id, key, rect, title: created.titleOf(item.id, key) })
      },
    }
    const light: EngineHost = { ...host, color: (c) => boardColor(c, false) }
    lightHost.current = light
    const created = new Engine(container.current!, host, board.document)
    engine.current = created
    setLive({ engine: created, light })
    created.focus()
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
    const ids = engine.current?.frames().map((f) => f.id) ?? []
    if (!ids.length) return void message.info(t('whiteboards.present.noFrames'))
    engine.current!.select([])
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

  // The host of the engine an earlier version is shown in: it draws, and nothing it does reaches the page.
  const readOnlyHost = useMemo<EngineHost>(
    () => ({ color: (c) => boardColor(c, dark.current), fontFamily: token.fontFamily, onChange: noop, onStateChange: noop, onEditText: noop, onEditTitle: noop, loadImage }),
    [token.fontFamily],
  )

  /** Opening the history saves what is pending first, so the newest state is in it. */
  function toggleHistory() {
    if (!historyOpen) void saveNow()
    else setPreview(null)
    setHistoryOpen(!historyOpen)
  }

  const versionLabel = (entry: BoardHistoryEntryDto) => {
    const when = new Date(entry.createdAt).toLocaleString(i18n.language, { dateStyle: 'medium', timeStyle: 'short' })
    return entry.name ? `${when} · ${entry.name}` : when
  }

  async function showVersion(entry: BoardHistoryEntryDto) {
    try {
      const version = await getVersion(board.id, entry.number)
      setPreview({ entry, document: version.document })
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.history.loadError')))
    }
  }

  /** Makes a version the board: the board as last saved is kept first, so this can be taken back too. */
  function restore(entry: BoardHistoryEntryDto) {
    if (status !== 'saved') return void message.warning(t('whiteboards.history.unsaved'))
    modal.confirm({
      title: t('whiteboards.history.restoreTitle', { label: versionLabel(entry) }),
      content: t('whiteboards.history.restoreHint'),
      okText: t('whiteboards.history.restore'),
      onOk: async () => {
        try {
          await restoreVersion(board.id, entry.number, savedVersion.current)
          message.success(t('whiteboards.history.restored'))
          await onReload()
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.history.restoreError')))
        }
      },
    })
  }

  /** The template copies the board as last saved: what is pending is saved first. */
  async function submitTemplate(templateName: string) {
    try {
      await saveNow()
      await saveTemplate.mutateAsync({ id: board.id, name: templateName })
      setTemplating(false)
      message.success(t('whiteboards.templates.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.templates.saveError')))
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

  const e = live?.engine
  // The one table or reference the database panel shows; it closes when the selection is something else.
  const picked = state?.selection.length === 1 ? live?.engine.item(state.selection[0]) : undefined
  const detailed = picked && (picked.type === 'dbtable' || picked.type === 'sequence' || picked.type === 'chart' || picked.type === 'records' || picked.type === 'slide' || picked.type === 'journey' || picked.type === 'storymap' || picked.data.reference) && !preview ? picked : undefined
  const showPanel = !!state?.selectionRect && state.selection.length > 0 && !state.busy && !editing && !titling && !preview

  function act(action: PanelAction) {
    if (!e) return
    if (action === 'front') e.bringToFront()
    else if (action === 'back') e.sendToBack()
    else if (action === 'forward') e.stepOrder(true)
    else if (action === 'backward') e.stepOrder(false)
    else if (action === 'group') e.group()
    else if (action === 'ungroup') e.ungroup()
    else if (action === 'lock') e.toggleLock()
    else if (action === 'copyStyle') e.copyStyle()
    else if (action === 'pasteStyle') e.pasteStyle()
    else e.deleteSelection()
    e.focus()
  }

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
          <Tooltip title={t('whiteboards.present.start')}>
            <Button type="text" icon={<PlayCircleOutlined />} aria-label={t('whiteboards.present.start')} onClick={present} />
          </Tooltip>
          <Tooltip title={t('whiteboards.find.title')}>
            <Button type={finding ? 'primary' : 'text'} icon={<SearchOutlined />} aria-label={t('whiteboards.find.title')} aria-pressed={finding} onClick={() => setFinding((on) => !on)} />
          </Tooltip>
          <Tooltip title={t('whiteboards.layers.title')}>
            <Button type={layersOpen ? 'primary' : 'text'} icon={<BlockOutlined />} aria-label={t('whiteboards.layers.title')} aria-pressed={layersOpen} onClick={() => setLayersOpen(!layersOpen)} />
          </Tooltip>
          <Tooltip title={t('whiteboards.history.title')}>
            <Button type={historyOpen ? 'primary' : 'text'} icon={<HistoryOutlined />} aria-label={t('whiteboards.history.title')} aria-pressed={historyOpen} onClick={toggleHistory} />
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
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            // The board's settings live in the engine: read them again each time the menu opens.
            onOpenChange={(open) => open && refreshSettings((n) => n + 1)}
            menu={{
              items: [
                {
                  key: 'background',
                  label: t('whiteboards.board.background'),
                  children: [undefined, 'none', ...BACKGROUNDS].map((color) => ({
                    key: `background-${color ?? 'default'}`,
                    label: color === undefined ? t('whiteboards.board.backgroundDefault') : color === 'none' ? t('whiteboards.board.backgroundPlain') : t(`whiteboards.colors.${color}`),
                    icon: <span className="inline-block h-3 w-3 rounded-sm border" style={{ background: boardColor(color && color !== 'none' ? color : 'canvas', isDark) }} />,
                    extra: e?.setting('background') === color ? <CheckOutlined /> : undefined,
                    onClick: () => e?.setSetting('background', color),
                  })),
                },
                {
                  key: 'lineJumps',
                  label: t('whiteboards.board.lineJumps'),
                  extra: e?.setting('lineJumps') === true ? <CheckOutlined /> : undefined,
                  onClick: () => e?.setSetting('lineJumps', e.setting('lineJumps') === true ? undefined : true),
                },
                { key: 'startView', label: t('whiteboards.board.startView'), onClick: () => e?.saveStartView() },
                ...(e?.setting('view') ? [{ key: 'clearStartView', label: t('whiteboards.board.clearStartView'), onClick: () => e?.setSetting('view', undefined) }] : []),
                { type: 'divider' as const },
                { key: 'import', label: t('whiteboards.import.title'), onClick: () => setImporting(true) },
                { key: 'export', label: t('whiteboards.export.title'), extra: 'Ctrl+Shift+E', onClick: () => setExporting(true) },
                { key: 'template', label: t('whiteboards.templates.saveAs'), onClick: () => setTemplating(true) },
                { key: 'shortcuts', label: t('whiteboards.shortcuts.title'), extra: '?', onClick: () => setShortcuts(true) },
              ],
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
        {!presenting && (
          <BoardToolbar
            pen={pen}
            onPen={(mode, color) => {
              setPen({ mode, color })
              e?.setPen(mode, color)
              e?.focus()
            }}
            isDark={isDark}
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
            onIcon={(icon) => {
              e?.setTool('icon', { icon })
              e?.focus()
            }}
            onImages={(files) => {
              e?.uploadImages(files)
              e?.focus()
            }}
            onLibraryImage={() => setPickingImage(true)}
          />
        )}
        {showPanel && (
          <StylePanel
            rect={state.selectionRect!}
            keys={state.style.keys}
            values={state.style.values}
            isDark={isDark}
            count={state.selection.length}
            hasGroup={state.hasGroup}
            locked={state.locked}
            canPasteStyle={state.canPasteStyle}
            link={
              state.selection.length === 1 && e?.item(state.selection[0]) && !itemType(e.item(state.selection[0])!.type).line
                ? {
                    value: e.item(state.selection[0])!.link,
                    frames: e.frames().filter((f) => f.id !== state.selection[0]).map((f) => ({ id: f.id, title: e.titleOf(f.id) })),
                    onChange: (link) => {
                      e.setLink(link)
                      e.focus()
                    },
                  }
                : null
            }
            onStyle={(key, value) => {
              if (key !== 'details') return e?.setSelectionStyle(key, value)
              setHistoryOpen(false)
              setDetails(true)
            }}
            onArrange={(way) => {
              e?.arrange(way)
              e?.focus()
            }}
            onAction={act}
          />
        )}
        {!presenting && (
          <Tooltip title={t(minimap ? 'whiteboards.board.hideMinimap' : 'whiteboards.board.showMinimap')} placement="left">
            <Button
              // Left of the assistant's floating button, which sits in the corner.
              className="!absolute bottom-4 right-[84px] z-10"
              icon={<CompassOutlined />}
              type={minimap ? 'primary' : 'default'}
              aria-label={t(minimap ? 'whiteboards.board.hideMinimap' : 'whiteboards.board.showMinimap')}
              aria-pressed={minimap}
              onClick={() => setMinimap((on) => !on)}
            />
          </Tooltip>
        )}
        {finding && live && <FindBar engine={live.engine} right={historyOpen ? 352 : 16} onClose={() => setFinding(false)} />}
        {presenting && live && <PresentOverlay engine={live.engine} frames={presenting} onExit={stopPresenting} />}
        {preview && (
          <VersionPreview
            host={readOnlyHost}
            document={preview.document}
            label={versionLabel(preview.entry)}
            canRestore={status === 'saved'}
            onRestore={() => restore(preview.entry)}
            onBack={() => {
              setPreview(null)
              e?.focus()
            }}
          />
        )}
        {details && detailed && live && (detailed.type === 'sequence' ? <SequencePanel engine={live.engine} item={detailed} onClose={() => setDetails(false)} /> : detailed.type === 'chart' ? <ChartPanel engine={live.engine} item={detailed} isDark={isDark} onClose={() => setDetails(false)} /> : detailed.type === 'records' ? <RecordsPanel engine={live.engine} item={detailed} isDark={isDark} onClose={() => setDetails(false)} /> : detailed.type === 'slide' ? <SlidesPanel engine={live.engine} item={detailed} onClose={() => setDetails(false)} /> : detailed.type === 'journey' ? <JourneyPanel engine={live.engine} item={detailed} isDark={isDark} onClose={() => setDetails(false)} /> : detailed.type === 'storymap' ? <StoryMapPanel engine={live.engine} item={detailed} isDark={isDark} onClose={() => setDetails(false)} /> : <DbPanel engine={live.engine} item={detailed} onClose={() => setDetails(false)} />)}
        {layersOpen && !historyOpen && live && <LayersPanel engine={live.engine} selected={state?.selection.length ?? 0} onClose={() => setLayersOpen(false)} />}
        {historyOpen && (
          <HistoryPanel
            boardId={board.id}
            previewing={preview?.entry.number ?? null}
            saved={status === 'saved'}
            onPreview={(entry) => void showVersion(entry)}
            onRestore={restore}
            onClose={toggleHistory}
          />
        )}
        <ImportDialog open={importing} engine={live?.engine ?? null} onClose={() => setImporting(false)} />
        <ExportDialog open={exporting} engine={live?.engine ?? null} host={live?.light ?? null} boardName={name} onClose={() => {
          setExporting(false)
          e?.focus()
        }} />
        <LibraryFilePicker
          open={pickingImage}
          imagesOnly
          title={t('whiteboards.images.pickTitle')}
          uploadLabel={t('whiteboards.images.uploadAndPlace')}
          onUpload={async (file) => {
            setPickingImage(false)
            e?.uploadImages([file])
            e?.focus()
          }}
          onPick={(file) => {
            setPickingImage(false)
            const added = addLibraryImage(file.id, board.id)
            added.catch((err: unknown) => message.error(toErrorMessage(err, t('whiteboards.images.uploadError', { name: file.name }))))
            e?.addImages([added])
            e?.focus()
          }}
          onClose={() => setPickingImage(false)}
        />
        <ShortcutsDialog open={shortcuts} onClose={() => {
          setShortcuts(false)
          e?.focus()
        }} />
        <BoardNameModal
          open={templating}
          title={t('whiteboards.templates.saveAs')}
          initialName={name}
          saving={saveTemplate.isPending}
          onSubmit={(value) => void submitTemplate(value)}
          onClose={() => setTemplating(false)}
        />
        {titling && (
          <FrameTitleInput
            key={`${titling.id}:${titling.key}`}
            rect={titling.rect}
            initial={titling.title}
            onDone={(title, way) => {
              setTitling(null)
              if (title !== null) e?.setTitle(titling.id, title, titling.key)
              // A database table goes on to its next cell (Enter on the last row adds a column).
              const next = e && title !== null && way && titling.key !== null ? e.nextTitle(titling.id, titling.key, way) : null
              const rect = next && e?.titleFrame(titling.id, next)
              if (next && rect) setTitling({ id: titling.id, key: next, rect, title: e!.titleOf(titling.id, next) })
              else e?.focus()
            }}
          />
        )}
        {editing && (
          <RichTextEditor
            frame={editing.frame}
            initial={editing.frame.initial}
            key={editing.item.id}
            plain={itemType(editing.item.type).plainText}
            blocks={editing.item.type === 'doc'}
            onTab={canBeNode(editing.item) ? (shift) => e?.addNode(editing.item.id, shift ? 'sibling' : 'child') : undefined}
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
