import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, Modal, Segmented, Select, Switch } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useCreateTopic, usePlugins, useUpdateTopic } from '../hooks/useRadar'
import { DELIVERIES, type Delivery, type TopicDto } from '../models'

const INTERVALS = [60, 180, 360, 720, 1440]
const LANGUAGES = ['pt', 'en', 'es']

interface TopicFormValues {
  query: string
  language?: string
  plugins: string[]
  delivery: Delivery
  intervalMinutes: number
  paused: boolean
}

/** A topic (R4): a search the radar runs on each chosen plugin, at least an hour apart. */
export function TopicFormModal({ open, radarId, topic, onClose }: { open: boolean; radarId: string; topic: TopicDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<TopicFormValues>()
  const { data: plugins = [] } = usePlugins()
  const create = useCreateTopic()
  const update = useUpdateTopic()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (topic)
      form.setFieldsValue({
        query: topic.query,
        language: topic.language ?? undefined,
        plugins: topic.plugins,
        delivery: topic.delivery,
        intervalMinutes: topic.intervalMinutes,
        paused: topic.status === 'paused',
      })
  }, [open, topic, form])

  async function submit(v: TopicFormValues) {
    const body = { radarId, query: v.query.trim(), language: v.language ?? null, plugins: v.plugins, delivery: v.delivery, intervalMinutes: v.intervalMinutes, paused: v.paused }
    try {
      if (topic) await update.mutateAsync({ id: topic.id, body })
      else await create.mutateAsync(body)
      message.success(t('radar.topicSaved'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t(topic ? 'radar.editTopicTitle' : 'radar.addTopicTitle')}
      width={560}
      onCancel={onClose}
      onOk={() => form.submit()}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: create.isPending || update.isPending }}
    >
      <Form
        form={form}
        layout="vertical"
        requiredMark={false}
        onFinish={submit}
        initialValues={{ plugins: ['google-news'], delivery: 'digest', intervalMinutes: 180, paused: false }}
      >
        <Form.Item name="query" label={t('radar.form.query')} extra={t('radar.form.queryHint')} rules={[{ required: true, whitespace: true, max: 200 }]}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="plugins" label={t('radar.form.searchIn')} rules={[{ required: true, type: 'array', min: 1 }]}>
          <Select mode="multiple" options={plugins.filter((p) => p.canSearch).map((p) => ({ value: p.key, label: t(`radar.plugins.${p.key}`, p.key) }))} />
        </Form.Item>
        <Form.Item name="language" label={t('radar.form.language')}>
          <Select allowClear options={LANGUAGES.map((l) => ({ value: l, label: t(`radar.languages.${l}`) }))} />
        </Form.Item>
        <Form.Item name="delivery" label={t('radar.form.delivery')}>
          <Segmented options={DELIVERIES.map((d) => ({ value: d, label: t(`radar.deliveries.${d}`) }))} />
        </Form.Item>
        <Form.Item name="intervalMinutes" label={t('radar.form.interval')}>
          <Select options={INTERVALS.map((m) => ({ value: m, label: t('radar.everyMinutes', { count: m }) }))} />
        </Form.Item>
        {topic && (
          <Form.Item name="paused" label={t('radar.form.paused')} valuePropName="checked">
            <Switch />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
