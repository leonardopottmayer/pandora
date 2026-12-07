import { useTranslation } from 'react-i18next'
import { Empty, Spin, Timeline, Typography } from 'antd'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { formatDateTime } from '@/modules/finances/lib/format'
import type { CustomFieldDto } from '../models'
import { useItemHistory } from '../hooks/useProjects'
import { historyLabel } from '../lib/customFields'

/** Every change to the item, newest first: which field went from what to what. */
export function ItemHistoryTab({ itemKey, fields }: { itemKey: string; fields: CustomFieldDto[] }) {
  const { t } = useTranslation()
  const { timeZone } = usePreferences()
  const { data, isLoading } = useItemHistory(itemKey)

  if (isLoading) return <Spin size="small" />
  if (!data?.length) return <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('projects.history.empty')} />

  return (
    <Timeline
      items={data.map((r) => ({
        key: r.id,
        content: (
          <div className="flex flex-col gap-1">
            <Typography.Text type="secondary" className="text-xs">{formatDateTime(r.changedAt, timeZone)}</Typography.Text>
            {r.changes.map((c, i) => (
              <div key={i} className="min-w-0 break-words text-sm">
                <Typography.Text strong>{historyLabel(c.field, fields, t)}</Typography.Text>{' '}
                {c.old != null && <Typography.Text delete type="secondary">{short(c.old)}</Typography.Text>}
                {c.old != null && c.new != null && ' → '}
                {c.new != null && <span>{c.field === 'comment' ? t(`projects.history.comment.${c.new}`) : short(c.new)}</span>}
              </div>
            ))}
          </div>
        ),
      }))}
    />
  )
}

const short = (text: string) => (text.length > 200 ? `${text.slice(0, 200)}…` : text)
