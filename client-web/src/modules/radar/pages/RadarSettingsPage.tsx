import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { App, Button, Form, Input, InputNumber, Select, Skeleton } from 'antd'
import { ArrowLeftOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { useDeleteRadar, useRadars, useUpdateRadar } from '../hooks/useRadar'
import { cleanWords } from '../lib/radar'
import type { RadarDto } from '../models'

type SettingsValues = Pick<RadarDto, 'name' | 'mustHave' | 'blocked' | 'interestProfile' | 'minRelevance' | 'minQuality'>

/** A radar's settings (`/radar/:radarId/settings`): name, words, what the AI looks for and the thresholds. */
export function RadarSettingsPage() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const { radarId = '' } = useParams()
  const { data: radars, isLoading } = useRadars()
  const update = useUpdateRadar()
  const remove = useDeleteRadar()
  const [form] = Form.useForm<SettingsValues>()
  const radar = radars?.find((r) => r.id === radarId)

  useEffect(() => {
    if (radar)
      form.setFieldsValue({
        name: radar.name, mustHave: radar.mustHave, blocked: radar.blocked, interestProfile: radar.interestProfile,
        minRelevance: radar.minRelevance, minQuality: radar.minQuality,
      })
  }, [radar, form])

  async function save(v: SettingsValues) {
    if (!radar) return
    try {
      await update.mutateAsync({
        id: radar.id,
        body: {
          ...radar, name: v.name.trim(), mustHave: cleanWords(v.mustHave), blocked: cleanWords(v.blocked),
          interestProfile: v.interestProfile?.trim() || null, minRelevance: v.minRelevance, minQuality: v.minQuality,
        },
      })
      message.success(t('radar.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  function confirmDelete() {
    if (!radar) return
    modal.confirm({
      title: t('radar.deleteConfirm'),
      content: t('radar.deleteHint'),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(radar.id)
          message.success(t('radar.deleted'))
          navigate('/radar')
        } catch (err) {
          message.error(toErrorMessage(err, t('radar.saveError')))
          throw err
        }
      },
    })
  }

  if (isLoading) return <Skeleton active />

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-3xl flex-col gap-6">
      <div className="flex items-start gap-2">
        <Link to={`/radar/${radarId}`}>
          <Button type="text" icon={<ArrowLeftOutlined />} aria-label={t('common.back')} />
        </Link>
        <PageHeading title={t('radar.settingsOf', { name: radar?.name ?? '' })} description={t('radar.settingsSubtitle')} />
      </div>

      <Form form={form} layout="vertical" requiredMark={false} onFinish={save} className="flex flex-col gap-6">
        <SettingsSection title={t('radar.settingsGeneral')}>
          <Form.Item name="name" label={t('radar.form.name')} rules={[{ required: true, whitespace: true, max: 60 }]}>
            <Input maxLength={60} />
          </Form.Item>
          <Form.Item name="mustHave" label={t('radar.form.mustHave')} extra={t('radar.form.mustHaveHint')}>
            <Select mode="tags" open={false} suffix={null} tokenSeparators={[',']} maxCount={30} />
          </Form.Item>
          <Form.Item name="blocked" label={t('radar.form.blocked')} extra={t('radar.form.blockedHint')}>
            <Select mode="tags" open={false} suffix={null} tokenSeparators={[',']} maxCount={30} />
          </Form.Item>
        </SettingsSection>
        <SettingsSection title={t('radar.settingsAi')}>
          <Form.Item name="interestProfile" label={t('radar.form.interestProfile')} extra={t('radar.form.interestProfileHint')} rules={[{ max: 2000 }]}>
            <Input.TextArea autoSize={{ minRows: 3, maxRows: 8 }} maxLength={2000} />
          </Form.Item>
          <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">
            <Form.Item name="minRelevance" label={t('radar.form.minRelevance')} extra={t('radar.form.minRelevanceHint')}>
              <InputNumber className="w-full" min={0} max={100} />
            </Form.Item>
            <Form.Item name="minQuality" label={t('radar.form.minQuality')} extra={t('radar.form.minQualityHint')}>
              <InputNumber className="w-full" min={0} max={100} />
            </Form.Item>
          </div>
          <div className="flex justify-between">
            <Button danger onClick={confirmDelete}>
              {t('radar.delete')}
            </Button>
            <Button type="primary" htmlType="submit" loading={update.isPending}>
              {t('common.save')}
            </Button>
          </div>
        </SettingsSection>
      </Form>
    </div>
  )
}
