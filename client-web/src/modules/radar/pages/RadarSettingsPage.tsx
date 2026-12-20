import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { App, Button, Form, Input, InputNumber, Modal, Select, Skeleton, Switch, Typography } from 'antd'
import { ArrowLeftOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { useDeleteRadar, usePreviewDigest, useRadars, useUpdateRadar } from '../hooks/useRadar'
import { cleanWords } from '../lib/radar'
import type { FeedItemDto, RadarDto } from '../models'

type SettingsValues = Pick<
  RadarDto,
  | 'name' | 'mustHave' | 'blocked' | 'interestProfile' | 'minRelevance' | 'minQuality' | 'groupStories' | 'briefing'
  | 'digestFrequency' | 'digestTime' | 'digestWeekday' | 'digestMaxItems' | 'discoveryShare'
>

const WEEKDAYS = [0, 1, 2, 3, 4, 5, 6]

/** A radar's settings (`/radar/:radarId/settings`): name, words, what the AI looks for, the thresholds and the digest. */
export function RadarSettingsPage() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const { radarId = '' } = useParams()
  const { data: radars, isLoading } = useRadars()
  const update = useUpdateRadar()
  const remove = useDeleteRadar()
  const preview = usePreviewDigest()
  const [previewItems, setPreviewItems] = useState<FeedItemDto[] | null>(null)
  const [form] = Form.useForm<SettingsValues>()
  const frequency = Form.useWatch('digestFrequency', form)
  const briefing = Form.useWatch('briefing', form)
  const radar = radars?.find((r) => r.id === radarId)

  useEffect(() => {
    if (radar)
      form.setFieldsValue({
        name: radar.name, mustHave: radar.mustHave, blocked: radar.blocked, interestProfile: radar.interestProfile,
        minRelevance: radar.minRelevance, minQuality: radar.minQuality, groupStories: radar.groupStories, briefing: radar.briefing,
        digestFrequency: radar.digestFrequency,
        digestTime: radar.digestTime.slice(0, 5), digestWeekday: radar.digestWeekday, digestMaxItems: radar.digestMaxItems,
        discoveryShare: radar.discoveryShare,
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
          groupStories: v.groupStories, briefing: v.briefing,
          digestFrequency: v.digestFrequency, digestTime: v.digestTime, digestWeekday: v.digestWeekday, digestMaxItems: v.digestMaxItems,
          discoveryShare: v.discoveryShare,
        },
      })
      message.success(t('radar.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  async function showPreview() {
    try {
      setPreviewItems(await preview.mutateAsync(radarId))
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
        <SettingsSection title={t('radar.settingsGeneral')} bodyClassName="p-4 sm:p-6">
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
        <SettingsSection title={t('radar.settingsAi')} bodyClassName="p-4 sm:p-6">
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
            <Form.Item name="groupStories" label={t('radar.form.groupStories')} extra={t('radar.form.groupStoriesHint')} valuePropName="checked">
              <Switch />
            </Form.Item>
            <Form.Item name="briefing" label={t('radar.form.briefing')} extra={t('radar.form.briefingHint')} valuePropName="checked">
              <Switch />
            </Form.Item>
          </div>
        </SettingsSection>
        <SettingsSection title={t('radar.settingsDigest')} bodyClassName="p-4 sm:p-6">
          <Typography.Paragraph type="secondary">{t('radar.settingsDigestHint')}</Typography.Paragraph>
          <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">
            <Form.Item name="digestFrequency" label={t('radar.form.digestFrequency')}>
              <Select options={(['daily', 'weekly', 'off'] as const).map((f) => ({ value: f, label: t(`radar.frequencies.${f}`) }))} />
            </Form.Item>
            <Form.Item name="digestTime" label={t('radar.form.digestTime')} rules={[{ required: true }]}>
              <Input type="time" disabled={frequency === 'off' && !briefing} />
            </Form.Item>
            {frequency === 'weekly' && (
              <Form.Item name="digestWeekday" label={t('radar.form.digestWeekday')}>
                <Select options={WEEKDAYS.map((d) => ({ value: d, label: t(`radar.weekdays.${d}`) }))} />
              </Form.Item>
            )}
            <Form.Item name="digestMaxItems" label={t('radar.form.digestMaxItems')}>
              <InputNumber className="w-full" min={1} max={50} disabled={frequency === 'off'} />
            </Form.Item>
            <Form.Item name="discoveryShare" label={t('radar.form.discoveryShare')} extra={t('radar.form.discoveryShareHint')}>
              <InputNumber className="w-full" min={0} max={50} suffix="%" disabled={frequency === 'off'} />
            </Form.Item>
          </div>
          <div>
            <Button onClick={showPreview} loading={preview.isPending}>
              {t('radar.previewDigest')}
            </Button>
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

      <Modal open={previewItems !== null} title={t('radar.previewTitle')} footer={null} onCancel={() => setPreviewItems(null)}>
        {previewItems?.length ? (
          <ol className="m-0 flex list-none flex-col gap-3 p-0">
            {previewItems.map((item, i) => (
              <li key={item.id} className="flex min-w-0 flex-col">
                <Typography.Link href={item.url} target="_blank" rel="noreferrer">
                  {i + 1}. {item.title}
                </Typography.Link>
                <Typography.Text type="secondary">{item.sourceName}</Typography.Text>
              </li>
            ))}
          </ol>
        ) : (
          <Typography.Text type="secondary">{t('radar.previewEmpty')}</Typography.Text>
        )}
      </Modal>
    </div>
  )
}
