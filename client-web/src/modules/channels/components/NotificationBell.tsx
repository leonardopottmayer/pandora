import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Badge, Button, Empty, Grid, Popover, Spin, Tooltip, Typography, theme } from 'antd'
import { BellOutlined, CheckCircleFilled, CloseCircleFilled, LoadingOutlined } from '@ant-design/icons'
import { timeAgo } from '@/lib/timeAgo'
import type { AppNotification } from '../models'
import {
  useAppNotificationEvents,
  useLatestAppNotifications,
  useMarkAllAppNotificationsRead,
  useMarkAppNotificationsRead,
} from '../hooks/useAppNotifications'

/** The icon for a process's state; a plain notification has none. */
export function StateIcon({ notification }: { notification: AppNotification }) {
  const { token } = theme.useToken()
  if (notification.state === 'running') return <LoadingOutlined style={{ color: token.colorPrimary }} />
  if (notification.state === 'done') return <CheckCircleFilled style={{ color: token.colorSuccess }} />
  if (notification.state === 'failed') return <CloseCircleFilled style={{ color: token.colorError }} />
  return null
}

/** "2/5 · 3 minutes ago": the progress of a running process, then when it last changed. */
export function NotificationMeta({ notification }: { notification: AppNotification }) {
  const { i18n } = useTranslation()
  const progress =
    notification.state === 'running' && notification.step != null && notification.steps != null
      ? `${notification.step}/${notification.steps} · `
      : ''
  return (
    <Typography.Text type="secondary" className="text-xs tabular-nums">
      {progress}
      {timeAgo(notification.updatedAt ?? notification.createdAt, i18n.language)}
    </Typography.Text>
  )
}

function BellItem({ notification, onOpen }: { notification: AppNotification; onOpen: () => void }) {
  const { token } = theme.useToken()
  return (
    <button
      type="button"
      onClick={onOpen}
      className="flex w-full cursor-pointer gap-3 border-0 border-b border-solid bg-transparent px-4 py-3 text-left last:border-b-0 hover:bg-black/5"
      style={{ borderColor: token.colorBorderSecondary }}
    >
      <span className="mt-0.5 w-4 shrink-0">
        <StateIcon notification={notification} />
      </span>
      <span className="flex min-w-0 flex-1 flex-col gap-0.5">
        <Typography.Text strong={!notification.read} className="truncate">
          {notification.title}
        </Typography.Text>
        {notification.body && (
          <Typography.Paragraph type="secondary" ellipsis={{ rows: 2 }} className="!mb-0 text-sm">
            {notification.body}
          </Typography.Paragraph>
        )}
        <NotificationMeta notification={notification} />
      </span>
      {!notification.read && (
        <span
          aria-hidden
          className="mt-2 h-2 w-2 shrink-0 rounded-full"
          style={{ background: token.colorPrimary }}
        />
      )}
    </button>
  )
}

const ALL_PATH = '/channels/notifications?tab=app'

/**
 * The bell in the top bar: the unread count, and the latest notifications in a panel under it. On a phone the
 * panel would not fit beside the bell, so the bell opens the full list instead.
 */
export function NotificationBell() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const narrow = !Grid.useBreakpoint().sm
  const { data, isLoading } = useLatestAppNotifications()
  const markRead = useMarkAppNotificationsRead()
  const markAllRead = useMarkAllAppNotificationsRead()
  useAppNotificationEvents()

  const unread = data?.unread ?? 0

  function openItem(notification: AppNotification) {
    if (!notification.read) markRead.mutate([notification.id])
    if (notification.link) {
      setOpen(false)
      navigate(notification.link)
    }
  }

  const panel = (
    <div className="flex w-[min(360px,calc(100vw-32px))] flex-col">
      <div
        className="flex items-center justify-between border-0 border-b border-solid px-4 py-2"
        style={{ borderColor: token.colorBorderSecondary }}
      >
        <Typography.Text strong>{t('notifications.bell.title')}</Typography.Text>
        <Button type="link" size="small" disabled={unread === 0} onClick={() => markAllRead.mutate()}>
          {t('notifications.bell.markAllRead')}
        </Button>
      </div>
      <div className="max-h-[min(480px,60dvh)] overflow-y-auto">
        {isLoading ? (
          <div className="p-6 text-center">
            <Spin />
          </div>
        ) : data?.items.length ? (
          data.items.map((n) => <BellItem key={n.id} notification={n} onOpen={() => openItem(n)} />)
        ) : (
          <Empty className="py-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('notifications.bell.empty')} />
        )}
      </div>
      <div className="border-0 border-t border-solid px-4 py-1 text-center" style={{ borderColor: token.colorBorderSecondary }}>
        <Button
          type="link"
          size="small"
          onClick={() => {
            setOpen(false)
            navigate(ALL_PATH)
          }}
        >
          {t('notifications.bell.seeAll')}
        </Button>
      </div>
    </div>
  )

  const bell = (
    <Button
      type="text"
      aria-label={t('notifications.bell.label', { count: unread })}
      onClick={narrow ? () => navigate(ALL_PATH) : undefined}
      icon={
        <Badge count={unread} overflowCount={99} size="small">
          <BellOutlined style={{ fontSize: 16 }} />
        </Badge>
      }
    />
  )

  if (narrow) return bell

  return (
    <Popover
      content={panel}
      trigger="click"
      placement="bottomRight"
      open={open}
      onOpenChange={setOpen}
      arrow={false}
      styles={{ container: { padding: 0 } }}
    >
      <Tooltip title={open ? undefined : t('notifications.bell.title')}>{bell}</Tooltip>
    </Popover>
  )
}
