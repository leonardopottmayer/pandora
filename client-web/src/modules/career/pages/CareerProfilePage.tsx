import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Form, Input, Skeleton } from 'antd'
import { MinusCircleOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProfileRequest } from '../models'
import { useProfile, useUpdateProfile } from '../hooks/useCareer'
import { optional } from '../lib/forms'

const MAX_LINKS = 10

/** The resume header: name, headline, contacts and links. */
export function CareerProfilePage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const profile = useProfile()
  const update = useUpdateProfile()
  const [form] = Form.useForm<ProfileRequest>()

  useEffect(() => {
    if (profile.data) form.setFieldsValue(profile.data)
  }, [profile.data, form])

  async function handleSave(v: ProfileRequest) {
    try {
      await update.mutateAsync({
        fullName: optional(v.fullName), headline: optional(v.headline), email: optional(v.email), phone: optional(v.phone),
        location: optional(v.location), links: (v.links ?? []).map((l) => ({ label: l.label.trim(), url: l.url.trim() })),
      })
      message.success(t('career.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerProfile')} description={t('career.profile.subtitle')} />
        <Button type="primary" loading={update.isPending} onClick={() => form.submit()}>{t('common.save')}</Button>
      </div>
      {profile.isLoading ? (
        <Skeleton active />
      ) : (
        <Form form={form} layout="vertical" onFinish={handleSave}>
          <SettingsSection title={t('career.profile.identity')}>
            <div className="grid grid-cols-1 gap-x-3 px-4 pt-4 sm:grid-cols-2">
              <Form.Item name="fullName" label={t('career.profile.fullName')}>
                <Input maxLength={120} />
              </Form.Item>
              <Form.Item name="headline" label={t('career.profile.headline')} extra={t('career.profile.headlineHelp')}>
                <Input maxLength={200} />
              </Form.Item>
              <Form.Item name="email" label={t('career.profile.email')} rules={[{ type: 'email', message: t('career.profile.emailInvalid') }]}>
                <Input maxLength={200} />
              </Form.Item>
              <Form.Item name="phone" label={t('career.profile.phone')}>
                <Input maxLength={40} />
              </Form.Item>
              <Form.Item name="location" label={t('career.location')}>
                <Input maxLength={120} />
              </Form.Item>
            </div>
          </SettingsSection>
          <div className="h-6" />
          <SettingsSection title={t('career.profile.links')}>
            <div className="px-4 pt-4">
              <Form.List name="links">
                {(fields, { add, remove }) => (
                  <>
                    {fields.map((field) => (
                      <div key={field.key} className="flex items-start gap-2">
                        <Form.Item name={[field.name, 'label']} className="w-36 shrink-0" rules={[{ required: true, whitespace: true, message: t('career.profile.linkLabelRequired') }]}>
                          <Input maxLength={40} placeholder={t('career.profile.linkLabel')} aria-label={t('career.profile.linkLabel')} />
                        </Form.Item>
                        <Form.Item name={[field.name, 'url']} className="min-w-0 flex-1" rules={[{ required: true, type: 'url', message: t('career.urlInvalid') }]}>
                          <Input maxLength={300} placeholder="https://" aria-label={t('career.profile.linkUrl')} />
                        </Form.Item>
                        <Button type="text" icon={<MinusCircleOutlined />} onClick={() => remove(field.name)} aria-label={t('career.profile.removeLink')} />
                      </div>
                    ))}
                    <Form.Item>
                      <Button icon={<PlusOutlined />} disabled={fields.length >= MAX_LINKS} onClick={() => add({ label: '', url: '' })}>
                        {t('career.profile.addLink')}
                      </Button>
                    </Form.Item>
                  </>
                )}
              </Form.List>
            </div>
          </SettingsSection>
        </Form>
      )}
    </div>
  )
}
