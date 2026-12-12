import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Breadcrumb, Button, Dropdown, Input, Switch, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, FolderAddOutlined, FolderFilled, PlusOutlined, SearchOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { BoardSummaryDto, FolderDto } from '../models'
import {
  useBoards, useCreateBoard, useCreateFolder, useDeleteBoard, useDeleteFolder, useFolders, useMoveBoard, useMoveFolder, useRenameBoard,
  useRenameFolder, useSetBoardArchived,
} from '../hooks/useWhiteboards'
import { MoveToFolderModal } from '../components/BoardFolders'
import { ROW_DRAG, folderPath } from '../lib/folders'
import { BoardNameModal } from '../components/BoardNameModal'
import { BoardThumb } from '../components/BoardThumb'
import { NewBoardModal } from '../components/NewBoardModal'

/** A list row: a folder of the open folder (or a search match), or a board. */
type Row = { kind: 'folder'; id: string; folder: FolderDto } | { kind: 'board'; id: string; board: BoardSummaryDto }

export function WhiteboardsListPage() {
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [archived, setArchived] = useState(false)
  const [search, setSearch] = useState('')
  const [naming, setNaming] = useState<BoardSummaryDto | 'new' | null>(null)
  const [moving, setMoving] = useState<Row | null>(null)
  // The row or path crumb a drag is over, to mark it.
  const [over, setOver] = useState<string | null>(null)
  // A folder being named: a new one inside `parentId`, or one being renamed.
  const [folderNaming, setFolderNaming] = useState<{ parentId: string | null } | FolderDto | null>(null)
  const [params, setParams] = useSearchParams()
  const { data, isLoading } = useBoards(archived)
  const folders = useFolders().data ?? []
  const folder = folders.some((f) => f.id === params.get('folder')) ? params.get('folder') : null
  const createFolder = useCreateFolder()
  const renameFolder = useRenameFolder()
  const moveFolder = useMoveFolder()
  const removeFolder = useDeleteFolder()
  const moveBoard = useMoveBoard()
  const create = useCreateBoard()
  const rename = useRenameBoard()
  const archive = useSetBoardArchived()
  const remove = useDeleteBoard()

  const query = search.trim().toLowerCase()
  // A search looks in every folder; otherwise the list is the open folder's.
  const boards = (data ?? []).filter((b) => (query ? b.name.toLowerCase().includes(query) : (b.folderId ?? null) === folder))
  const shownFolders = folders.filter((f) => (query ? f.name.toLowerCase().includes(query) : f.parentId === folder))
  const rows: Row[] = [
    ...shownFolders.map((f) => ({ kind: 'folder' as const, id: f.id, folder: f })),
    ...boards.map((b) => ({ kind: 'board' as const, id: b.id, board: b })),
  ]
  const path = folderPath(folders, folder)
  const pathText = (id: string | null) => folderPath(folders, id).map((f) => f.name).join(' / ')

  function openFolder(id: string | null) {
    setSearch('')
    setParams(id ? { folder: id } : {}, { replace: true })
  }

  async function run(action: () => Promise<unknown>, success?: string) {
    try {
      await action()
      if (success) message.success(success)
      return true
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.folders.saveError')))
      return false
    }
  }

  async function submitFolderName(name: string) {
    const target = folderNaming
    if (!target) return
    const ok = 'id' in target
      ? await run(() => renameFolder.mutateAsync({ id: target.id, name }))
      : await run(async () => openFolder((await createFolder.mutateAsync({ name, parentId: target.parentId })).id))
    if (ok) setFolderNaming(null)
  }

  function confirmDeleteFolder(f: FolderDto) {
    modal.confirm({
      title: t('whiteboards.folders.deleteConfirm'),
      content: t('whiteboards.folders.deleteHint', { name: f.name }),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        if (await run(() => removeFolder.mutateAsync(f.id), t('whiteboards.folders.deleted')) && folder === f.id) openFolder(f.parentId)
      },
    })
  }

  /** Moves a board or folder; `drag` is what a row carries (`board:<id>` or `folder:<id>`). */
  function move(drag: string, to: string | null) {
    const [kind, id] = drag.split(':')
    if (!id || id === to) return Promise.resolve(false)
    return kind === 'folder'
      ? run(() => moveFolder.mutateAsync({ id, parentId: to }), t('whiteboards.folders.folderMoved'))
      : run(() => moveBoard.mutateAsync({ id, folderId: to }), t('whiteboards.folders.moved'))
  }

  async function submitMove(to: string | null) {
    if (moving && (await move(`${moving.kind}:${moving.id}`, to))) setMoving(null)
  }

  /** Makes a row or crumb take a dragged row, moving it into `to`. */
  function dropTarget(key: string, to: string | null) {
    return {
      onDragOver: (e: React.DragEvent) => {
        if (!e.dataTransfer.types.includes(ROW_DRAG)) return
        e.preventDefault()
        setOver(key)
      },
      onDragLeave: () => setOver(null),
      onDrop: (e: React.DragEvent) => {
        setOver(null)
        const drag = e.dataTransfer.getData(ROW_DRAG)
        if (!drag) return
        e.preventDefault()
        void move(drag, to)
      },
    }
  }

  async function submitName(name: string, templateId?: string, packTemplate?: string) {
    try {
      if (naming === 'new') {
        const board = await create.mutateAsync({ name, templateId, packTemplate, folderId: folder })
        navigate(`/whiteboards/${board.id}`)
      } else if (naming) {
        await rename.mutateAsync({ id: naming.id, name })
        message.success(t('whiteboards.boards.renamed'))
      }
      setNaming(null)
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.boards.saveError')))
    }
  }

  async function toggleArchived(board: BoardSummaryDto) {
    try {
      await archive.mutateAsync({ id: board.id, archived: !board.archived })
      message.success(board.archived ? t('whiteboards.boards.unarchived') : t('whiteboards.boards.archived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.boards.saveError')))
    }
  }

  function confirmDelete(board: BoardSummaryDto) {
    modal.confirm({
      title: t('whiteboards.boards.deleteConfirm'),
      content: board.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(board.id)
          message.success(t('whiteboards.boards.deleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.boards.deleteError')))
        }
      },
    })
  }

  const date = (d: string) => new Date(d).toLocaleString(i18n.language, { dateStyle: 'short', timeStyle: 'short' })

  function folderRow(f: FolderDto) {
    const inner = folders.filter((x) => x.parentId === f.id).length
    const held = (data ?? []).filter((b) => b.folderId === f.id).length
    return (
      <div className="flex min-w-0 items-center gap-3">
        <div className="flex h-12 w-20 shrink-0 items-center justify-center rounded" style={{ background: token.colorFillTertiary }}>
          <FolderFilled style={{ fontSize: 24, color: token.colorPrimary }} />
        </div>
        <div className="flex min-w-0 flex-col">
          <a onClick={(e) => { e.stopPropagation(); openFolder(f.id) }}>{f.name}</a>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[
              ...(query && f.parentId ? [pathText(f.parentId)] : []),
              t('whiteboards.folders.boards', { count: held }),
              ...(inner ? [t('whiteboards.folders.folders', { count: inner })] : []),
            ].join(' · ')}
          </Typography.Text>
        </div>
      </div>
    )
  }

  function boardRow(board: BoardSummaryDto) {
    return (
      <div className="flex min-w-0 items-center gap-3">
        <BoardThumb id={board.id} hasPicture={board.hasPicture} at={board.updatedAt} className="h-12 w-20" />
        <div className="flex min-w-0 flex-col">
          <span className="flex flex-wrap items-center gap-2">
            <Link to={`/whiteboards/${board.id}`} style={board.archived ? { color: token.colorTextTertiary } : undefined}>
              {board.name}
            </Link>
            {board.archived && <Tag>{t('whiteboards.boards.archivedStatus')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[
              ...(query && board.folderId ? [pathText(board.folderId)] : []),
              t('whiteboards.boards.items', { count: board.itemCount }),
              t('whiteboards.boards.updated', { date: date(board.updatedAt ?? board.createdAt) }),
            ].join(' · ')}
          </Typography.Text>
        </div>
      </div>
    )
  }

  function rowMenu(row: Row) {
    if (row.kind === 'folder') {
      return [
        { key: 'open', label: t('whiteboards.folders.open'), onClick: () => openFolder(row.id) },
        { key: 'rename', label: t('whiteboards.boards.rename'), onClick: () => setFolderNaming(row.folder) },
        { key: 'move', label: t('whiteboards.folders.moveTo'), onClick: () => setMoving(row) },
        { type: 'divider' as const },
        { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDeleteFolder(row.folder) },
      ]
    }
    const board = row.board
    return [
      { key: 'rename', label: t('whiteboards.boards.rename'), onClick: () => setNaming(board) },
      { key: 'move', label: t('whiteboards.folders.moveTo'), onClick: () => setMoving(row) },
      {
        key: 'archive',
        label: board.archived ? t('whiteboards.boards.unarchive') : t('whiteboards.boards.archive'),
        onClick: () => void toggleArchived(board),
      },
      { type: 'divider' as const },
      { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(board) },
    ]
  }

  const columns: ColumnsType<Row> = [
    {
      title: t('whiteboards.boards.board'),
      key: 'name',
      render: (_, row) => (row.kind === 'folder' ? folderRow(row.folder) : boardRow(row.board)),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, row) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: rowMenu(row) }}>
            <Button
              type="text"
              size="small"
              icon={<EllipsisOutlined />}
              aria-label={t('whiteboards.boards.moreActions', { name: row.kind === 'folder' ? row.folder.name : row.board.name })}
            />
          </Dropdown>
        </span>
      ),
    },
  ]

  const crumb = (key: string, to: string | null, label: string, link: boolean) => (
    <span
      className="rounded px-1"
      style={over === key ? { outline: `2px solid ${token.colorPrimary}` } : undefined}
      {...dropTarget(key, to)}
    >
      {link ? <a onClick={() => openFolder(to)}>{label}</a> : label}
    </span>
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.whiteboards')} description={t('whiteboards.boards.subtitle')} />
        <div className="flex flex-wrap gap-2">
          <Button icon={<FolderAddOutlined />} onClick={() => setFolderNaming({ parentId: folder })}>
            {t('whiteboards.folders.new')}
          </Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setNaming('new')}>
            {t('whiteboards.boards.new')}
          </Button>
        </div>
      </div>

      <div className="flex min-w-0 flex-col gap-3">
        <Breadcrumb
          items={
            query
              ? [{ title: t('whiteboards.templates.results') }]
              : [
                  { title: crumb('root', null, t('whiteboards.folders.root'), path.length > 0) },
                  ...path.map((f, i) => ({ title: crumb(f.id, f.id, f.name, i < path.length - 1) })),
                ]
          }
        />

        <SettingsSection
          extra={
            <div className="flex flex-wrap items-center gap-3">
              <Input
                allowClear
                size="small"
                prefix={<SearchOutlined />}
                placeholder={t('whiteboards.boards.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className="w-48"
              />
              <label className="flex cursor-pointer items-center gap-2 text-sm" style={{ color: token.colorTextSecondary }}>
                <Switch size="small" checked={archived} onChange={setArchived} />
                {t('whiteboards.boards.showArchived')}
              </label>
            </div>
          }
        >
          <Table
            rowKey={(row) => `${row.kind}:${row.id}`}
            loading={isLoading}
            dataSource={rows}
            columns={columns}
            pagination={false}
            size="middle"
            onRow={(row) => ({
              onClick: () => (row.kind === 'folder' ? openFolder(row.id) : navigate(`/whiteboards/${row.id}`)),
              className: 'cursor-pointer',
              style: over === row.id ? { outline: `2px solid ${token.colorPrimary}`, outlineOffset: -2 } : undefined,
              draggable: true,
              onDragStart: (e) => {
                e.dataTransfer.setData(ROW_DRAG, `${row.kind}:${row.id}`)
                e.dataTransfer.effectAllowed = 'move'
              },
              ...(row.kind === 'folder' ? dropTarget(row.id, row.id) : {}),
            })}
            locale={{ emptyText: folder ? t('whiteboards.folders.empty') : t('whiteboards.boards.empty') }}
          />
        </SettingsSection>
      </div>

      <NewBoardModal open={naming === 'new'} saving={create.isPending} onSubmit={(name, templateId, packTemplate) => void submitName(name, templateId, packTemplate)} onClose={() => setNaming(null)} />
      {moving && (
        <MoveToFolderModal
          key={moving.id}
          folders={folders}
          current={moving.kind === 'folder' ? moving.folder.parentId : moving.board.folderId}
          exclude={moving.kind === 'folder' ? moving.id : undefined}
          saving={moveBoard.isPending || moveFolder.isPending}
          onSubmit={(id) => void submitMove(id)}
          onClose={() => setMoving(null)}
        />
      )}
      <BoardNameModal
        open={folderNaming !== null}
        title={folderNaming && 'id' in folderNaming ? t('whiteboards.folders.rename') : t('whiteboards.folders.new')}
        initialName={folderNaming && 'id' in folderNaming ? folderNaming.name : ''}
        saving={createFolder.isPending || renameFolder.isPending}
        onSubmit={(name) => void submitFolderName(name)}
        onClose={() => setFolderNaming(null)}
      />
      <BoardNameModal
        open={naming !== null && naming !== 'new'}
        title={t('whiteboards.boards.rename')}
        initialName={naming && naming !== 'new' ? naming.name : ''}
        saving={rename.isPending}
        onSubmit={(name) => void submitName(name)}
        onClose={() => setNaming(null)}
      />
    </div>
  )
}
