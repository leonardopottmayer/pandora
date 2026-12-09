import { useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Input, Switch, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, ImportOutlined, PlusOutlined, SearchOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { BoardSummaryDto } from '../models'
import { useBoards, useCreateBoard, useDeleteBoard, useRenameBoard, useSetBoardArchived } from '../hooks/useWhiteboards'
import { BoardNameModal } from '../components/BoardNameModal'
import { BoardThumb } from '../components/BoardThumb'
import { NewBoardModal } from '../components/NewBoardModal'
import { importBackup, readBackup } from '../services/backup'
import { whiteboardKeys } from '../hooks/queryKeys'

export function WhiteboardsListPage() {
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [archived, setArchived] = useState(false)
  const [search, setSearch] = useState('')
  const [naming, setNaming] = useState<BoardSummaryDto | 'new' | null>(null)
  const { data, isLoading } = useBoards(archived)
  const create = useCreateBoard()
  const rename = useRenameBoard()
  const archive = useSetBoardArchived()
  const remove = useDeleteBoard()
  const queryClient = useQueryClient()
  const picker = useRef<HTMLInputElement>(null)
  const [importing, setImporting] = useState(false)

  /** A board from a backup file (W5 D5): a new board, its images uploaded again, then opened. */
  async function importFile(file: File) {
    let backup
    try {
      backup = readBackup(await file.text())
    } catch (err) {
      message.error(t(err instanceof Error && err.message === 'version' ? 'whiteboards.backup.newer' : 'whiteboards.backup.invalid'))
      return
    }
    setImporting(true)
    try {
      const id = await importBackup(backup, (backup.title || file.name.replace(/\.board\.json$|\.json$/i, '')).slice(0, 100))
      await queryClient.invalidateQueries({ queryKey: whiteboardKeys.all })
      navigate(`/whiteboards/${id}`)
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.backup.importError')))
    } finally {
      setImporting(false)
    }
  }

  const boards = (data ?? []).filter((b) => b.name.toLowerCase().includes(search.trim().toLowerCase()))

  async function submitName(name: string, templateId?: string) {
    try {
      if (naming === 'new') {
        const board = await create.mutateAsync({ name, templateId })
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

  const columns: ColumnsType<BoardSummaryDto> = [
    {
      title: t('whiteboards.boards.board'),
      dataIndex: 'name',
      render: (name: string, board) => (
        <div className="flex min-w-0 items-center gap-3">
        <BoardThumb id={board.id} hasPicture={board.hasPicture} at={board.updatedAt} className="h-12 w-20" />
        <div className="flex min-w-0 flex-col">
          <span className="flex flex-wrap items-center gap-2">
            <Link to={`/whiteboards/${board.id}`} style={board.archived ? { color: token.colorTextTertiary } : undefined}>
              {name}
            </Link>
            {board.archived && <Tag>{t('whiteboards.boards.archivedStatus')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[
              t('whiteboards.boards.items', { count: board.itemCount }),
              t('whiteboards.boards.updated', { date: new Date(board.updatedAt ?? board.createdAt).toLocaleString(i18n.language, { dateStyle: 'short', timeStyle: 'short' }) }),
            ].join(' · ')}
          </Typography.Text>
        </div>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, board) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'rename', label: t('whiteboards.boards.rename'), onClick: () => setNaming(board) },
                {
                  key: 'archive',
                  label: board.archived ? t('whiteboards.boards.unarchive') : t('whiteboards.boards.archive'),
                  onClick: () => void toggleArchived(board),
                },
                { type: 'divider' as const },
                { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(board) },
              ],
            }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('whiteboards.boards.moreActions', { name: board.name })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.whiteboards')} description={t('whiteboards.boards.subtitle')} />
        <div className="flex gap-2">
          <input
            ref={picker}
            type="file"
            accept=".json,application/json"
            hidden
            onChange={(e) => {
              const file = e.target.files?.[0]
              e.target.value = ''
              if (file) void importFile(file)
            }}
          />
          <Button icon={<ImportOutlined />} loading={importing} onClick={() => picker.current?.click()}>
            {t('whiteboards.backup.import')}
          </Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setNaming('new')}>
            {t('whiteboards.boards.new')}
          </Button>
        </div>
      </div>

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
          rowKey="id"
          loading={isLoading}
          dataSource={boards}
          columns={columns}
          pagination={false}
          size="middle"
          onRow={(board) => ({ onClick: () => navigate(`/whiteboards/${board.id}`), className: 'cursor-pointer' })}
          locale={{ emptyText: t('whiteboards.boards.empty') }}
        />
      </SettingsSection>

      <NewBoardModal open={naming === 'new'} saving={create.isPending} onSubmit={(name, templateId) => void submitName(name, templateId)} onClose={() => setNaming(null)} />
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
