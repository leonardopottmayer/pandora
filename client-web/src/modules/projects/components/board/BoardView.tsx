import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Select, Typography, theme } from 'antd'
import type { MenuProps } from 'antd'
import { DownOutlined, RightOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import type { BoardCardDto, BoardColumnDto, BoardDto, ProjectDetailDto } from '../../models'
import { useMoveCard } from '../../hooks/useBoards'
import { processLookup } from '../../lib/process'
import { cellKey, groupCards, headerRows, laneName, leafColumns, leafPaths, resolveDrop, wip } from '../../lib/boards'
import { dropNeighbours } from '../../lib/planning'
import { BoardCard } from './BoardCard'

const LEAF_WIDTH = 272

/** Where the card lands among the cell's cards; the backend ranks it between them. */
type RankAt = { afterItemId?: string; beforeItemId?: string }

interface PendingMove {
  card: BoardCardDto
  columnId: string
  laneId: string
  reasons: string[]
  rank?: RankAt
}

/** The kanban: nested column headers, lanes as rows, cards dragged between leaves and lanes and reordered within one. */
export function BoardView({ board, detail, onOpen }: { board: BoardDto; detail: ProjectDetailDto; onOpen: (itemKey: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const move = useMoveCard()
  const [dragging, setDragging] = useState<BoardCardDto | null>(null)
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set())
  const [pending, setPending] = useState<PendingMove | null>(null)
  const [reason, setReason] = useState<string | null>(null)

  const { types } = processLookup(detail)
  const canMove = detail.project.role !== 'reader'
  const leaves = leafColumns(board.columns)
  const rows = headerRows(board.columns)
  const cells = groupCards(board.cards)
  const paths = leafPaths(board.columns)
  const lanes = [...board.lanes].sort((a, b) => a.position - b.position)
  const grid = { display: 'grid', gridTemplateColumns: `repeat(${leaves.length}, ${LEAF_WIDTH}px)` }
  const cardFields = detail.fields.filter((f) => board.cardFields.includes(f.id))
  const border = `1px solid ${token.colorBorderSecondary}`

  async function send(card: BoardCardDto, columnId: string, laneId: string, chosen: string | null, rank?: RankAt) {
    try {
      await move.mutateAsync({
        key: board.projectKey,
        id: board.id,
        body: { itemId: card.itemId, version: card.version, columnId, laneId, reason: chosen, ...rank },
      })
    } catch (err) {
      // The board refetches either way (the hook invalidates on settle).
      message.error(toErrorMessage(err, t('projects.boards.moveError')))
    }
  }

  function attempt(card: BoardCardDto, leaf: BoardColumnDto, laneId: string, rank?: RankAt) {
    const drop = resolveDrop(card, leaf, laneId, types.get(card.itemTypeId))
    // Within its own cell only the order changes.
    if (drop.kind === 'same') {
      if (rank) void send(card, leaf.id, laneId, null, rank)
    } else if (drop.kind === 'not-mapped') message.warning(t('projects.boards.notMapped'))
    else if (drop.kind === 'not-allowed') message.warning(t('projects.boards.notAllowed'))
    else if (drop.kind === 'move') {
      if (drop.reasons.length) {
        setReason(null)
        setPending({ card, columnId: leaf.id, laneId, reasons: drop.reasons, rank })
      } else void send(card, leaf.id, laneId, null, rank)
    }
  }

  // Dropped on a card: within its cell the card takes that card's place, from elsewhere it goes right before it.
  function dropOnCard(cellCards: BoardCardDto[], index: number, leaf: BoardColumnDto, laneId: string) {
    if (!dragging) return
    const from = cellCards.findIndex((c) => c.itemId === dragging.itemId)
    if (from >= 0) {
      const n = dropNeighbours(cellCards, from, index)
      if (n) attempt(dragging, leaf, laneId, { afterItemId: n.after?.itemId, beforeItemId: n.before?.itemId })
    } else attempt(dragging, leaf, laneId, { afterItemId: cellCards[index - 1]?.itemId, beforeItemId: cellCards[index].itemId })
  }

  const accepts = (leaf: BoardColumnDto, laneId: string) => {
    if (!dragging) return false
    const kind = resolveDrop(dragging, leaf, laneId, types.get(dragging.itemTypeId)).kind
    return kind === 'move'
  }

  // The touch alternative to dragging: every leaf (and lane, with more than one), the impossible ones disabled.
  function moveMenu(card: BoardCardDto): MenuProps['items'] {
    const type = types.get(card.itemTypeId)
    const usable = (leaf: BoardColumnDto, laneId: string) => resolveDrop(card, leaf, laneId, type).kind === 'move'
    return [
      {
        type: 'group',
        label: t('projects.boards.moveTo'),
        children: leaves.map((leaf) =>
          lanes.length > 1
            ? {
                key: leaf.id,
                label: paths.get(leaf.id),
                children: lanes.map((lane) => ({
                  key: cellKey(leaf.id, lane.id),
                  label: laneName(lane, t),
                  disabled: !usable(leaf, lane.id),
                  onClick: () => attempt(card, leaf, lane.id),
                })),
              }
            : {
                key: leaf.id,
                label: paths.get(leaf.id),
                disabled: !usable(leaf, card.laneId),
                onClick: () => attempt(card, leaf, card.laneId),
              },
        ),
      },
    ]
  }

  const toggle = (laneId: string) =>
    setCollapsed((prev) => {
      const next = new Set(prev)
      if (next.has(laneId)) next.delete(laneId)
      else next.add(laneId)
      return next
    })

  return (
    <div className="w-fit min-w-full">
      {/* Opaque and tinted like a table header, so the cards going under it don't show through. */}
      <div
        className="sticky top-0 z-10"
        style={{ ...grid, background: token.colorBgContainer, boxShadow: `inset 0 0 0 9999px ${token.colorFillAlter}` }}
      >
        {rows.flat().map(({ column, row, col, colSpan, rowSpan }) => {
          const w = wip(column)
          return (
            <div
              key={column.id}
              className="flex min-w-0 flex-wrap items-center gap-x-2 px-3 py-2 text-sm font-medium"
              style={{
                gridColumn: `${col} / span ${colSpan}`,
                gridRow: `${row} / span ${rowSpan}`,
                borderRight: border,
                borderBottom: border,
                // The color the user picked for the column.
                borderTop: column.color ? `3px solid ${column.color}` : undefined,
              }}
            >
              <span className="truncate">{column.name}</span>
              <span
                className="ml-auto shrink-0 text-xs tabular-nums"
                style={{ color: w.over ? token.colorWarning : token.colorTextSecondary, fontWeight: w.over ? 600 : undefined }}
                title={w.limit != null ? t('projects.boards.wipTitle', { count: w.count, limit: w.limit }) : undefined}
              >
                {w.limit != null ? t('projects.boardPage.wipOf', { count: w.count, limit: w.limit }) : w.count}
              </span>
              {/* What the column means, in the open: the definition of done the admin wrote for it. */}
              {column.children.length === 0 && column.definitionOfDone && (
                <span className="basis-full truncate text-xs font-normal" title={column.definitionOfDone} style={{ color: token.colorTextSecondary }}>
                  {column.definitionOfDone}
                </span>
              )}
            </div>
          )
        })}
      </div>

      {lanes.map((lane) => {
        const open = !collapsed.has(lane.id)
        const count = board.cards.filter((c) => c.laneId === lane.id).length
        return (
          <div key={lane.id}>
            {lanes.length > 1 && (
              <div style={{ borderBottom: border, background: token.colorFillQuaternary }}>
                <button
                  type="button"
                  aria-expanded={open}
                  onClick={() => toggle(lane.id)}
                  className="sticky left-0 flex cursor-pointer items-center gap-2 border-0 bg-transparent px-3 py-1.5 text-xs font-semibold uppercase tracking-wider"
                  style={{ color: token.colorTextSecondary }}
                >
                  {open ? <DownOutlined /> : <RightOutlined />}
                  {laneName(lane, t)} · {count}
                </button>
              </div>
            )}
            {open && (
              <div style={grid}>
                {leaves.map((leaf) => {
                  const target = accepts(leaf, lane.id)
                  return (
                    <div
                      key={leaf.id}
                      data-testid={`cell-${leaf.id}-${lane.id}`}
                      className="flex min-h-24 flex-col gap-2 p-2"
                      style={{ borderRight: border, borderBottom: border, background: target ? token.colorPrimaryBg : undefined }}
                      onDragOver={(e) => {
                        if (target) e.preventDefault()
                      }}
                      onDrop={(e) => {
                        e.preventDefault()
                        if (dragging) attempt(dragging, leaf, lane.id)
                        setDragging(null)
                      }}
                    >
                      {(cells.get(cellKey(leaf.id, lane.id)) ?? []).map((card, index, cellCards) => (
                        <div
                          key={card.itemId}
                          onDragOver={(e) => {
                            if (target || cellCards.some((c) => c.itemId === dragging?.itemId)) e.preventDefault()
                          }}
                          onDrop={(e) => {
                            e.preventDefault()
                            e.stopPropagation()
                            dropOnCard(cellCards, index, leaf, lane.id)
                            setDragging(null)
                          }}
                        >
                          <BoardCard
                            card={card}
                            type={types.get(card.itemTypeId)}
                            fields={board.cardFields}
                            customFields={cardFields}
                            dragging={dragging?.itemId === card.itemId}
                            moveMenu={canMove ? moveMenu(card) : undefined}
                            onDragStart={
                              canMove
                                ? (e) => {
                                    // Firefox starts a drag only with data set.
                                    e.dataTransfer.setData('text/plain', card.key)
                                    e.dataTransfer.effectAllowed = 'move'
                                    setDragging(card)
                                  }
                                : undefined
                            }
                            onDragEnd={() => setDragging(null)}
                            onOpen={() => onOpen(card.key)}
                          />
                        </div>
                      ))}
                    </div>
                  )
                })}
              </div>
            )}
          </div>
        )
      })}

      <Modal
        open={!!pending}
        title={t('projects.boards.reasonTitle')}
        okText={t('projects.boards.move')}
        cancelText={t('common.cancel')}
        confirmLoading={move.isPending}
        onCancel={() => setPending(null)}
        onOk={async () => {
          if (pending) await send(pending.card, pending.columnId, pending.laneId, reason, pending.rank)
          setPending(null)
        }}
        width={400}
        destroyOnHidden
      >
        <Typography.Paragraph type="secondary">{pending && `${pending.card.key} · ${pending.card.title}`}</Typography.Paragraph>
        <Select
          className="w-full"
          allowClear
          autoFocus
          aria-label={t('projects.items.reason')}
          placeholder={t('projects.items.reason')}
          value={reason ?? undefined}
          onChange={(v) => setReason(v ?? null)}
          options={pending?.reasons.map((r) => ({ value: r, label: r }))}
        />
      </Modal>
    </div>
  )
}
