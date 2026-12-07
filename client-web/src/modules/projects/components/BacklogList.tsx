import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { toErrorMessage } from '@/lib/api/envelope'
import type { BacklogItemDto, IterationDto, ProjectDetailDto } from '../models'
import { useRankItem, useSetItemIteration } from '../hooks/usePlanning'
import { processLookup } from '../lib/process'
import { dropNeighbours, flattenIterations, sprintsOf } from '../lib/planning'
import { ItemTypeMark, StateLabel } from './ProcessMarks'
import { RowMenu } from './process/RowMenu'

interface BacklogListProps {
  items: BacklogItemDto[]
  detail: ProjectDetailDto
  iterations: IterationDto[]
  loading?: boolean
  emptyText: ReactNode
  onOpen: (itemKey: string) => void
  /** Row checkboxes, for bulk edit: the selected item ids. */
  selection?: { ids: string[]; onChange: (ids: string[]) => void }
}

/** Rows by rank: drag one onto another to take its place; the `⋯` menu moves it to a sprint or back to the backlog. */
export function BacklogList({ items, detail, iterations, loading, emptyText, onOpen, selection }: BacklogListProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const rank = useRankItem()
  const setIteration = useSetItemIteration()
  const [dragIndex, setDragIndex] = useState<number | null>(null)
  const lookup = processLookup(detail)
  const canWrite = detail.project.role !== 'reader'
  const paths = new Map(flattenIterations(iterations).map((f) => [f.column.id, f.column.path]))
  const openSprints = sprintsOf(iterations).filter((s) => s.state !== 'closed')

  async function drop(to: number) {
    const from = dragIndex
    setDragIndex(null)
    if (from == null) return
    const n = dropNeighbours(items, from, to)
    if (!n) return
    try {
      await rank.mutateAsync({ itemKey: items[from].key, afterKey: n.after?.key, beforeKey: n.before?.key })
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.backlog.rankError')))
    }
  }

  async function moveTo(item: BacklogItemDto, iterationId: string | null) {
    try {
      await setIteration.mutateAsync({ itemKey: item.key, iterationId })
      message.success(t('projects.backlog.moved', { key: item.key }))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.items.saveError')))
    }
  }

  const columns: ColumnsType<BacklogItemDto> = [
    {
      title: t('projects.items.title'),
      key: 'title',
      render: (_, item) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex min-w-0 items-center gap-2">
            <ItemTypeMark type={lookup.typeOf(item)} />
            <Typography.Text type="secondary" className="shrink-0 tabular-nums">{item.key}</Typography.Text>
            <span className="truncate">{item.title}</span>
          </span>
          {item.iterationId && (
            <Typography.Text type="secondary" className="truncate text-xs">{paths.get(item.iterationId)}</Typography.Text>
          )}
        </div>
      ),
    },
    {
      title: t('projects.items.state'),
      key: 'state',
      width: 130,
      responsive: ['md'],
      render: (_, item) => <StateLabel state={lookup.stateOf(item)} />,
    },
    {
      title: t('projects.backlog.effort'),
      key: 'effort',
      width: 120,
      align: 'right',
      render: (_, item) => (
        <span className="tabular-nums" style={{ color: token.colorTextSecondary }}>
          {[
            item.storyPoints != null && t('projects.boards.points', { count: item.storyPoints }),
            item.remainingWork != null && t('projects.boards.hours', { count: item.remainingWork }),
          ]
            .filter(Boolean)
            .join(' · ') || '—'}
        </span>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, item) => (
        <RowMenu
          label={t('projects.items.moreActions', { name: item.key })}
          items={[
            { key: 'open', label: t('projects.backlog.open'), onClick: () => onOpen(item.key) },
            ...(canWrite
              ? [
                  {
                    key: 'sprint',
                    label: t('projects.backlog.moveToSprint'),
                    children: [
                      ...openSprints.map((s) => ({
                        key: s.id,
                        label: s.path,
                        disabled: s.id === item.iterationId,
                        onClick: () => moveTo(item, s.id),
                      })),
                      { key: 'backlog', label: t('projects.backlog.backlog'), disabled: !item.iterationId, onClick: () => moveTo(item, null) },
                    ],
                  },
                ]
              : []),
          ]}
        />
      ),
    },
  ]

  return (
    <Table
      rowKey="id"
      tableLayout="fixed"
      size="middle"
      pagination={false}
      loading={loading}
      dataSource={items}
      columns={columns}
      locale={{ emptyText }}
      rowSelection={selection && { selectedRowKeys: selection.ids, onChange: (keys) => selection.onChange(keys.map(String)) }}
      onRow={(item, index = 0) => ({
        onClick: () => onOpen(item.key),
        className: 'cursor-pointer',
        draggable: canWrite,
        style: dragIndex === index ? { opacity: 0.5 } : undefined,
        onDragStart: (e) => {
          // Firefox starts a drag only with data set.
          e.dataTransfer.setData('text/plain', item.key)
          e.dataTransfer.effectAllowed = 'move'
          setDragIndex(index)
        },
        onDragOver: (e) => {
          if (dragIndex != null) e.preventDefault()
        },
        onDrop: (e) => {
          e.preventDefault()
          void drop(index)
        },
        onDragEnd: () => setDragIndex(null),
      })}
    />
  )
}
