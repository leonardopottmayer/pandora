import type { DragEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Tag, Typography, theme } from 'antd'
import type { MenuProps } from 'antd'
import { CalendarOutlined, CheckSquareOutlined, UserOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { useAuth } from '@/modules/identity/context/auth-context'
import { formatDate } from '@/modules/finances/lib/format'
import type { BoardCardDto, CustomFieldDto, CustomValue, ItemTypeDto } from '../../models'
import { ItemTypeMark } from '../ProcessMarks'
import { RowMenu } from '../process/RowMenu'

interface BoardCardProps {
  card: BoardCardDto
  type: ItemTypeDto | undefined
  /** The board's card fields: system names and custom field ids. */
  fields: string[]
  customFields: CustomFieldDto[]
  /** The "Move to…" menu; none when the user can't move cards. */
  moveMenu?: MenuProps['items']
  dragging: boolean
  onDragStart?: (e: DragEvent) => void
  onDragEnd?: () => void
  onOpen: () => void
}

/** One item on the board: type, key and title, then the fields the board chose. */
export function BoardCard({ card, type, fields, customFields, moveMenu, dragging, onDragStart, onDragEnd, onOpen }: BoardCardProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { user } = useAuth()
  const show = (f: string) => fields.includes(f)
  const due = card.dueDate?.slice(0, 10)
  const late = !!due && due < dayjs().format('YYYY-MM-DD')

  const meta = [
    show('assignee') && card.assigneeId && (
      <span key="assignee"><UserOutlined /> {card.assigneeId === user?.id ? user.name : t('projects.comments.someone')}</span>
    ),
    show('storyPoints') && card.storyPoints != null && <span key="points">{t('projects.boards.points', { count: card.storyPoints })}</span>,
    show('remainingWork') && card.remainingWork != null && <span key="remaining">{t('projects.boards.hours', { count: card.remainingWork })}</span>,
    show('dueDate') && due && (
      <span key="due" style={late ? { color: token.colorError } : undefined}><CalendarOutlined /> {formatDate(due)}</span>
    ),
    show('childrenProgress') && card.childCount > 0 && (
      <span key="children"><CheckSquareOutlined /> {card.childDoneCount}/{card.childCount}</span>
    ),
  ].filter(Boolean)

  const custom = customFields
    .filter((f) => show(f.id) && card.custom[f.id] != null && card.custom[f.id] !== '')
    .map((f) => ({ field: f, text: customText(f, card.custom[f.id], t, user) }))

  return (
    <div
      draggable={!!onDragStart}
      onDragStart={onDragStart}
      onDragEnd={onDragEnd}
      onClick={onOpen}
      className="flex cursor-pointer flex-col gap-1.5 rounded-lg p-2.5"
      style={{
        border: `1px solid ${token.colorBorderSecondary}`,
        // A style rule's color is the user's choice: a left border, so the card stays readable.
        borderLeft: card.styleColor ? `4px solid ${card.styleColor}` : undefined,
        background: token.colorBgContainer,
        opacity: dragging ? 0.5 : 1,
      }}
    >
      <div className="flex items-center gap-2">
        <ItemTypeMark type={type} />
        {show('id') && <Typography.Text type="secondary" className="text-xs tabular-nums">{card.key}</Typography.Text>}
        <span className="flex-1" />
        {moveMenu && <RowMenu label={t('projects.boards.cardActions', { name: card.key })} items={moveMenu} />}
      </div>
      <span className="break-words text-sm">{card.title}</span>
      {meta.length > 0 && (
        <div className="flex flex-wrap gap-x-3 gap-y-1 text-xs tabular-nums" style={{ color: token.colorTextSecondary }}>
          {meta}
        </div>
      )}
      {show('tags') && card.tags.length > 0 && (
        <div className="flex flex-wrap gap-1">
          {card.tags.map((tag) => (
            <Tag key={tag} variant="filled" className="m-0">{tag}</Tag>
          ))}
        </div>
      )}
      {custom.map(({ field, text }) => (
        <span key={field.id} className="truncate text-xs" style={{ color: token.colorTextSecondary }}>
          {field.name}: {text}
        </span>
      ))}
    </div>
  )
}

function customText(
  field: CustomFieldDto,
  value: CustomValue,
  t: (key: string) => string,
  user: { id: string; name: string } | null | undefined,
): string {
  const option = (id: string) => field.config.options?.find((o) => o.id === id)?.label ?? id
  switch (field.type) {
    case 'boolean':
      return t(value ? 'common.yes' : 'common.no')
    case 'single-select':
      return option(String(value))
    case 'multi-select':
      return (value as string[]).map(option).join(', ')
    case 'date':
      return formatDate(String(value))
    case 'user':
      return value === user?.id ? user.name : String(value)
    default:
      return String(value)
  }
}
