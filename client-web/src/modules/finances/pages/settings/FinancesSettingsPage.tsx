import { Alert, App, Switch } from 'antd'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { SettingRow } from '@/components/settings/SettingRow'
import { toErrorMessage } from '@/lib/api/envelope'
import { useFinancesPreferences, useSaveFinancesPreferences } from '../../hooks/usePreferences'

export function FinancesSettingsPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data: preferences, error } = useFinancesPreferences()
  const save = useSaveFinancesPreferences()

  async function toggleReceipts(readReceiptsWithAi: boolean) {
    try {
      await save.mutateAsync({ readReceiptsWithAi })
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.settings.saveError')))
    }
  }

  if (error) return <Alert type="error" showIcon title={error.message} />

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-6">
      <PageHeading title={t('finances.settings.title')} description={t('finances.settings.intro')} />

      <SettingsSection title={t('finances.settings.groupReceipts')}>
        <SettingRow
          label={t('finances.settings.readReceiptsLabel')}
          description={
            <>
              {t('finances.settings.readReceiptsDesc')}{' '}
              <Link to="/settings/assistant">{t('finances.settings.assistantLink')}</Link>
            </>
          }
          control={
            <Switch
              checked={preferences?.readReceiptsWithAi ?? false}
              disabled={!preferences}
              loading={save.isPending}
              onChange={toggleReceipts}
              aria-label={t('finances.settings.readReceiptsLabel')}
            />
          }
        />
      </SettingsSection>
    </div>
  )
}
