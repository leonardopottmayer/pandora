import { useMemo, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Input, Modal, Spin, Typography, theme } from 'antd'
import { CloseOutlined, EditOutlined, EllipsisOutlined, RobotOutlined, RollbackOutlined, SaveOutlined, TagOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { whiteboardKeys } from '../hooks/queryKeys'
import type { BoardHistoryEntryDto, BoardHistorySource } from '../models'
import { listVersions, renameVersion, saveVersion } from '../services/whiteboards.service'

interface Props {
  boardId: string
  /** The version shown on the canvas, if any. */
  previewing: number | null
  /** False while the board has changes not saved yet: naming the current state waits for them. */
  saved: boolean
  onPreview: (entry: BoardHistoryEntryDto) => void
  onRestore: (entry: BoardHistoryEntryDto) => void
  onClose: () => void
}

const ICONS: Record<BoardHistorySource, React.ReactNode> = {
  edit: <EditOutlined />,
  agent: <RobotOutlined />,
  restore: <RollbackOutlined />,
  named: <TagOutlined />,
}

/** Entries of the same source within the same hour show as one row until opened (display only, as Notes does). */
function grouped(entries: BoardHistoryEntryDto[]): BoardHistoryEntryDto[][] {
  const hour = (e: BoardHistoryEntryDto) => new Date(e.createdAt).setMinutes(0, 0, 0)
  const groups: BoardHistoryEntryDto[][] = []
  for (const entry of entries) {
    const last = groups.at(-1)?.[0]
    if (last && !entry.name && !last.name && last.source === entry.source && hour(last) === hour(entry)) groups.at(-1)!.push(entry)
    else groups.push([entry])
  }
  return groups
}

/**
 * The board's history (W8 D4): earlier states newest first; a row shows that state on the canvas, read-only. "Save
 * version" keeps the board as last saved with a name; a row's menu names it or restores it.
 */
export function HistoryPanel({ boardId, previewing, saved, onPreview, onRestore, onClose }: Props) {
  const { t, i18n } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  const { data, isLoading } = useQuery({
    queryKey: whiteboardKeys.versions(boardId),
    queryFn: () => listVersions(boardId),
    staleTime: 0,
    gcTime: 0,
  })
  const [open, setOpen] = useState<Set<number>>(new Set())
  const [naming, setNaming] = useState<{ number: number | null; name: string } | null>(null)
  const groups = useMemo(() => grouped(data ?? []), [data])

  const when = (iso: string) => {
    const date = new Date(iso)
    const today = date.toDateString() === new Date().toDateString()
    return date.toLocaleString(i18n.language, today ? { timeStyle: 'short' } : { dateStyle: 'medium', timeStyle: 'short' })
  }

  async function submitName() {
    if (!naming) return
    const name = naming.name.trim().slice(0, 80)
    try {
      if (naming.number === null) await saveVersion(boardId, name)
      else await renameVersion(boardId, naming.number, name)
      setNaming(null)
      await queryClient.invalidateQueries({ queryKey: whiteboardKeys.versions(boardId) })
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.history.saveError')))
    }
  }

  const row = (entry: BoardHistoryEntryDto, more: number, groupOpen: boolean) => (
    <div
      key={entry.number}
      role="button"
      tabIndex={0}
      className="flex cursor-pointer items-center gap-2 rounded px-2 py-1.5"
      style={{ background: previewing === entry.number ? token.colorPrimaryBg : undefined }}
      onClick={() => onPreview(entry)}
      onKeyDown={(e) => e.key === 'Enter' && onPreview(entry)}
    >
      <span style={{ color: token.colorTextSecondary }}>{ICONS[entry.source]}</span>
      <div className="min-w-0 flex-1">
        <Typography.Text className="block truncate" strong={!!entry.name}>
          {entry.name ?? when(entry.createdAt)}
        </Typography.Text>
        <Typography.Text type="secondary" className="block truncate text-xs">
          {entry.name ? `${when(entry.createdAt)} · ` : ''}
          {t(`whiteboards.history.sources.${entry.source}`, { number: entry.restoredFrom })}
          {' · '}
          {t('whiteboards.history.items', { count: entry.itemCount })}
        </Typography.Text>
      </div>
      {more > 0 && (
        <Button
          type="link"
          size="small"
          onClick={(e) => {
            e.stopPropagation()
            setOpen((was) => {
              const next = new Set(was)
              if (groupOpen) next.delete(entry.number)
              else next.add(entry.number)
              return next
            })
          }}
        >
          {groupOpen ? t('whiteboards.history.less') : t('whiteboards.history.more', { count: more })}
        </Button>
      )}
      <Dropdown
        trigger={['click']}
        menu={{
          items: [
            { key: 'name', label: t(entry.name ? 'whiteboards.history.rename' : 'whiteboards.history.name') },
            { key: 'restore', label: t('whiteboards.history.restore') },
          ],
          onClick: ({ key, domEvent }) => {
            domEvent.stopPropagation()
            if (key === 'name') setNaming({ number: entry.number, name: entry.name ?? '' })
            else onRestore(entry)
          },
        }}
      >
        <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('whiteboards.history.actions')} onClick={(e) => e.stopPropagation()} />
      </Dropdown>
    </div>
  )

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.history.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.history.title')}</Typography.Text>
        <div className="flex items-center gap-1">
          <Button size="small" icon={<SaveOutlined />} disabled={!saved} onClick={() => setNaming({ number: null, name: '' })}>
            {t('whiteboards.history.save')}
          </Button>
          <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
        </div>
      </div>
      <div className="min-h-0 flex-1 overflow-auto p-1">
        {isLoading && <Spin className="m-4 block" />}
        {!isLoading && !groups.length && (
          <Typography.Text type="secondary" className="block p-3">{t('whiteboards.history.empty')}</Typography.Text>
        )}
        {groups.map(([first, ...rest]) => {
          const groupOpen = open.has(first.number)
          return [row(first, rest.length, groupOpen), ...(groupOpen ? rest.map((e) => row(e, 0, false)) : [])]
        })}
      </div>
      <Modal
        open={!!naming}
        title={t(naming?.number === null ? 'whiteboards.history.save' : 'whiteboards.history.name')}
        okText={t('common.save')}
        okButtonProps={{ disabled: naming?.number === null && !naming?.name.trim() }}
        onOk={() => void submitName()}
        onCancel={() => setNaming(null)}
        destroyOnHidden
      >
        <Input
          autoFocus
          maxLength={80}
          value={naming?.name}
          placeholder={t('whiteboards.history.namePlaceholder')}
          onChange={(e) => setNaming((n) => (n ? { ...n, name: e.target.value } : n))}
          onPressEnter={() => void submitName()}
        />
      </Modal>
    </div>
  )
}
