import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { Tabs } from 'antd'
import { PageHeading } from '@/components/settings/PageHeading'
import { AppNotificationHistory } from '../components/AppNotificationHistory'
import { DeliveryHistory } from '../components/DeliveryHistory'
import { NotificationSettingsForm } from '../components/NotificationSettingsForm'

const HISTORY_TAB = 'history'
const APP_TAB = 'app'
const SETTINGS_TAB = 'settings'
const TABS = [HISTORY_TAB, APP_TAB]

export function NotificationsPage() {
  const { t } = useTranslation()
  const [searchParams, setSearchParams] = useSearchParams()
  const requested = searchParams.get('tab')
  const tab = requested && TABS.includes(requested) ? requested : SETTINGS_TAB

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-4">
      <PageHeading title={t('notifications.pageTitle')} description={t('notifications.pageSubtitle')} />
      <Tabs
        activeKey={tab}
        onChange={(next) => setSearchParams(next === SETTINGS_TAB ? {} : { tab: next }, { replace: true })}
        items={[
          { key: SETTINGS_TAB, label: t('notifications.tabSettings'), children: <NotificationSettingsForm /> },
          { key: APP_TAB, label: t('notifications.app.tab'), children: <AppNotificationHistory /> },
          { key: HISTORY_TAB, label: t('notifications.historyTitle'), children: <DeliveryHistory /> },
        ]}
      />
    </div>
  )
}
