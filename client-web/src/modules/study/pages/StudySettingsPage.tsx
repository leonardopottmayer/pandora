import { useRef } from 'react'
import { Alert, App, InputNumber, Skeleton, Switch, TimePicker, Typography } from 'antd'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import dayjs from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { SettingRow } from '@/components/settings/SettingRow'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { toErrorMessage } from '@/lib/api/envelope'
import { studyKeys } from '../hooks/queryKeys'
import { useStudySettings, useUpdateStudySettings } from '../hooks/useStudy'
import type { StudySettingsDto } from '../models'

const TIME_FORMAT = 'HH:mm'

export function StudySettingsPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { timeZone } = usePreferences()
  const { data: settings, error } = useStudySettings()
  const update = useUpdateStudySettings()
  const queryClient = useQueryClient()
  const queue = useRef(Promise.resolve())

  // Each control saves the whole settings with its own change, on top of the copy in the cache, which it
  // writes first. The saves go one after another, so quick changes reach the server in order.
  function save(change: Partial<StudySettingsDto>) {
    const current = queryClient.getQueryData<StudySettingsDto>(studyKeys.settings())
    if (!current) return
    const next = { ...current, ...change }
    queryClient.setQueryData(studyKeys.settings(), next)
    queue.current = queue.current.then(() =>
      update.mutateAsync(next).then(
        () => undefined,
        (err: unknown) => {
          message.error(toErrorMessage(err, t('study.saveError')))
          void queryClient.invalidateQueries({ queryKey: studyKeys.settings() })
        },
      ),
    )
  }

  if (error) return <Alert type="error" showIcon title={error.message} />
  if (!settings) return <Skeleton active />

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-6">
      <PageHeading title={t('study.settings.title')} description={t('study.settings.intro')} />

      <SettingsSection title={t('study.settings.groupReminder')}>
        <SettingRow
          label={t('study.settings.reminderLabel')}
          description={t('study.settings.reminderDesc')}
          control={<Switch checked={settings.reminderEnabled} onChange={(reminderEnabled) => save({ reminderEnabled })} />}
        />
        <SettingRow
          label={t('study.settings.timeLabel')}
          description={t('study.settings.timeDesc', { timeZone })}
          control={
            <TimePicker
              format={TIME_FORMAT}
              minuteStep={5}
              allowClear={false}
              needConfirm={false}
              disabled={!settings.reminderEnabled}
              value={dayjs(settings.reminderTime, TIME_FORMAT)}
              aria-label={t('study.settings.timeLabel')}
              onChange={(next) => next && save({ reminderTime: next.format(TIME_FORMAT) })}
            />
          }
        />
        <SettingRow
          label={t('study.settings.channelsLabel')}
          description={t('study.settings.channelsDesc')}
          control={
            <Link to="/channels/notifications" className="whitespace-nowrap text-sm font-medium">
              {t('study.settings.channelsLink')}
            </Link>
          }
        />
      </SettingsSection>

      <SettingsSection title={t('study.settings.groupLimits')}>
        <Typography.Paragraph type="secondary" className="!mb-0 px-4 pt-3 text-sm">
          {t('study.settings.limitsIntro')}
        </Typography.Paragraph>
        <SettingRow
          label={t('study.settings.newLabel')}
          description={t('study.settings.newDesc')}
          control={
            <InputNumber
              key={settings.defaultNewCardsPerDay}
              min={0}
              max={1000}
              precision={0}
              defaultValue={settings.defaultNewCardsPerDay}
              aria-label={t('study.settings.newLabel')}
              onBlur={(e) => saveLimit('defaultNewCardsPerDay', e.target.value)}
              onPressEnter={(e) => (e.target as HTMLInputElement).blur()}
            />
          }
        />
        <SettingRow
          label={t('study.settings.reviewsLabel')}
          description={t('study.settings.reviewsDesc')}
          control={
            <InputNumber
              key={settings.defaultReviewsPerDay}
              min={0}
              max={10000}
              precision={0}
              defaultValue={settings.defaultReviewsPerDay}
              aria-label={t('study.settings.reviewsLabel')}
              onBlur={(e) => saveLimit('defaultReviewsPerDay', e.target.value)}
              onPressEnter={(e) => (e.target as HTMLInputElement).blur()}
            />
          }
        />
      </SettingsSection>
    </div>
  )

  function saveLimit(field: 'defaultNewCardsPerDay' | 'defaultReviewsPerDay', raw: string) {
    const value = Number.parseInt(raw, 10)
    if (Number.isNaN(value) || value === queryClient.getQueryData<StudySettingsDto>(studyKeys.settings())?.[field]) return
    save({ [field]: value })
  }
}
