import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, InputNumber, Modal, Select, TreeSelect } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useCreateTopic, useStudyCatalog, useStudySettings, useStudyTopics, useUpdateTopic } from '../hooks/useStudy'
import { withDescendants } from '../lib/topicTree'
import type { TopicDto, TopicRequest } from '../models'

interface Props {
  open: boolean
  /** Topic being edited; absent = create mode. */
  topic?: TopicDto | null
  onClose: () => void
  onCreated?: (topic: TopicDto) => void
}

export function TopicFormModal({ open, topic, onClose, onCreated }: Props) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<TopicRequest>()
  const create = useCreateTopic()
  const update = useUpdateTopic()
  const { data: catalog } = useStudyCatalog()
  const { data: settings } = useStudySettings()
  const { data: topics = [] } = useStudyTopics()
  // A topic cannot go under itself or below itself.
  const blocked = topic ? withDescendants(topics, topic.id) : new Set<string>()
  const parents = topics
    .filter((x) => !x.archivedAt || x.id === topic?.parentId)
    .map((x) => ({ id: x.id, pId: x.parentId ?? 0, value: x.id, title: x.name, disabled: blocked.has(x.id) }))

  useEffect(() => {
    if (!open) return
    form.resetFields()
    form.setFieldsValue(topic ?? {
      newCardsPerDay: settings?.defaultNewCardsPerDay ?? 10,
      reviewsPerDay: settings?.defaultReviewsPerDay ?? 100,
      schedulerKey: 'fsrs',
    })
  }, [open, topic, form, settings])

  async function submit(values: TopicRequest) {
    const body = {
      ...values, description: values.description || null, parentId: values.parentId ?? null,
      icon: topic?.icon ?? null, color: topic?.color ?? null,
    }
    try {
      if (topic) {
        await update.mutateAsync({ id: topic.id, body })
        message.success(t('study.topics.saved'))
      } else {
        onCreated?.(await create.mutateAsync(body))
        message.success(t('study.topics.created'))
      }
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('study.topics.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t(topic ? 'study.topics.editTitle' : 'study.topics.newTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: create.isPending || update.isPending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={submit}>
        <Form.Item name="name" label={t('study.topics.name')} rules={[{ required: true, whitespace: true, message: t('study.topics.nameRequired') }]}>
          <Input maxLength={80} placeholder={t('study.topics.namePlaceholder')} />
        </Form.Item>
        <Form.Item name="description" label={t('study.topics.description')}>
          <Input.TextArea maxLength={500} autoSize={{ minRows: 2, maxRows: 5 }} />
        </Form.Item>
        <Form.Item name="parentId" label={t('study.topics.parent')}>
          <TreeSelect
            allowClear
            showSearch={{ treeNodeFilterProp: 'title' }}
            treeDefaultExpandAll
            treeDataSimpleMode={{ id: 'id', pId: 'pId', rootPId: 0 }}
            treeData={parents}
            placeholder={t('study.topics.noParent')}
          />
        </Form.Item>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="newCardsPerDay" label={t('study.topics.newPerDay')} rules={[{ required: true }]}>
            <InputNumber min={0} max={1000} className="w-full" />
          </Form.Item>
          <Form.Item name="reviewsPerDay" label={t('study.topics.reviewsPerDay')} rules={[{ required: true }]}>
            <InputNumber min={0} max={10000} className="w-full" />
          </Form.Item>
        </div>
        <Form.Item
          name="schedulerKey"
          label={t('study.topics.scheduler')}
          extra={topic ? t('study.topics.schedulerHelp') : undefined}
          rules={[{ required: true }]}
        >
          <Select options={(catalog?.schedulers ?? ['fsrs']).map((key) => ({ value: key, label: t(`study.schedulers.${key}`, key) }))} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
