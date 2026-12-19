import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Alert, App, Button, Dropdown, Table, Typography, theme } from 'antd'
import { EllipsisOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import type { AppNotification } from '../models'
import {
  useAppNotificationHistory,
  useDeleteAppNotification,
  useMarkAppNotificationsRead,
} from '../hooks/useAppNotifications'
import { NotificationMeta, StateIcon } from './NotificationBell'

/** Every notification the bell received, newest first; the row opens its link. */
export function AppNotificationHistory() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const history = useAppNotificationHistory()
  const markRead = useMarkAppNotificationsRead()
  const remove = useDeleteAppNotification()

  const rows = history.data?.pages.flatMap((page) => page.items) ?? []

  function open(notification: AppNotification) {
    if (!notification.read) markRead.mutate([notification.id])
    if (notification.link) navigate(notification.link)
  }

  function confirmDelete(notification: AppNotification) {
    modal.confirm({
      title: t('notifications.app.deleteConfirm'),
      content: notification.title,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      onOk: () =>
        remove.mutateAsync(notification.id).catch((err) => {
          message.error(toErrorMessage(err, t('notifications.saveError')))
        }),
    })
  }

  if (history.error) return <Alert type="error" showIcon title={t('notifications.app.loadError')} />

  return (
    <div className="flex flex-col gap-3">
      <div
        className="overflow-hidden rounded-xl"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <Table<AppNotification>
          rowKey="id"
          size="small"
          tableLayout="fixed"
          pagination={false}
          showHeader={false}
          loading={history.isLoading}
          dataSource={rows}
          locale={{ emptyText: t('notifications.bell.empty') }}
          onRow={(row) => ({ onClick: () => open(row), className: row.link ? 'cursor-pointer' : undefined })}
          columns={[
            { key: 'state', width: 36, render: (_, row) => <StateIcon notification={row} /> },
            {
              key: 'text',
              render: (_, row) => (
                <div className="flex min-w-0 flex-col">
                  <Typography.Text strong={!row.read} className="truncate">
                    {row.title}
                  </Typography.Text>
                  {row.body && (
                    <Typography.Text type="secondary" className="truncate text-sm">
                      {row.body}
                    </Typography.Text>
                  )}
                  <NotificationMeta notification={row} />
                </div>
              ),
            },
            {
              key: 'menu',
              width: 48,
              render: (_, row) => (
                <span onClick={(e) => e.stopPropagation()}>
                  <Dropdown
                    trigger={['click']}
                    placement="bottomRight"
                    menu={{
                      items: [
                        ...(row.read
                          ? []
                          : [{ key: 'read', label: t('notifications.app.markRead'), onClick: () => markRead.mutate([row.id]) }]),
                        { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(row) },
                      ],
                    }}
                  >
                    <Button
                      type="text"
                      size="small"
                      icon={<EllipsisOutlined />}
                      aria-label={t('notifications.app.moreActions', { name: row.title })}
                    />
                  </Dropdown>
                </span>
              ),
            },
          ]}
        />
      </div>
      {history.hasNextPage && (
        <Button className="self-center" loading={history.isFetchingNextPage} onClick={() => void history.fetchNextPage()}>
          {t('notifications.app.loadMore')}
        </Button>
      )}
    </div>
  )
}
