import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Checkbox, Form, Input, Modal, Select, theme } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useCreateCard, useUpdateCard } from '../hooks/useStudy'
import { CARD_KINDS, type CardContent, type CardDto, type CardKind, type SourcePageDto } from '../models'

interface Props {
  open: boolean
  topicId: string
  /** Card being edited; absent = create mode. */
  card?: CardDto | null
  /** The topic's source pages, to say which one a card came from. */
  pages: SourcePageDto[]
  onClose: () => void
}

interface Values {
  kind: CardKind
  sourcePageId?: string
  front?: string
  back?: string
  question?: string
  options?: { text: string; correct?: boolean }[]
  explanation?: string
  answer?: string
  accept?: string[]
  prompt?: string
  keyPoints?: string
}

function toValues(card: CardDto): Values {
  const c = card.content as unknown as Record<string, never>
  const base: Values = { kind: card.kind, sourcePageId: card.sourcePageId ?? undefined, ...c }
  if (card.kind === 'multiple-choice')
    base.options = (c.options as string[]).map((text, i) => ({ text, correct: (c.correct as number[]).includes(i) }))
  if (card.kind === 'explain') base.keyPoints = (c.keyPoints as string[]).join('\n')
  return base
}

function toContent(v: Values): CardContent {
  switch (v.kind) {
    case 'basic': return { front: v.front!, back: v.back! }
    case 'multiple-choice': {
      const options = v.options ?? []
      return {
        question: v.question!,
        options: options.map((o) => o.text),
        correct: options.flatMap((o, i) => (o.correct ? [i] : [])),
        ...(v.explanation ? { explanation: v.explanation } : {}),
      }
    }
    case 'short-answer': return { question: v.question!, answer: v.answer!, ...(v.accept?.length ? { accept: v.accept } : {}) }
    case 'explain': return { prompt: v.prompt!, keyPoints: (v.keyPoints ?? '').split('\n').map((s) => s.trim()).filter(Boolean) }
  }
}

export function CardFormModal({ open, topicId, card, pages, onClose }: Props) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { token } = theme.useToken()
  const [form] = Form.useForm<Values>()
  const create = useCreateCard()
  const update = useUpdateCard()
  const kind = Form.useWatch('kind', form)
  const required = (key: string) => [{ required: true, whitespace: true, message: t(key) }]

  useEffect(() => {
    if (!open) return
    form.resetFields()
    form.setFieldsValue(card ? toValues(card) : { kind: 'basic', options: [{ text: '' }, { text: '' }] })
  }, [open, card, form])

  async function submit(values: Values) {
    const body = { content: toContent(values), graderKey: card?.graderKey ?? null, sourcePageId: values.sourcePageId ?? null }
    try {
      if (card) await update.mutateAsync({ id: card.id, body })
      else await create.mutateAsync({ topicId, body: { ...body, kind: values.kind } })
      message.success(t(card ? 'study.cards.saved' : 'study.cards.created'))
      if (card) onClose()
      else form.setFieldsValue({ front: '', back: '', question: '', answer: '', prompt: '', keyPoints: '', explanation: '', accept: [], options: [{ text: '' }, { text: '' }] })
    } catch (err) {
      message.error(toErrorMessage(err, t('study.cards.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      width={640}
      title={t(card ? 'study.cards.editTitle' : 'study.cards.newTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: create.isPending || update.isPending }}
      okText={t('common.save')}
      cancelText={t(card ? 'common.cancel' : 'common.close')}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" onFinish={submit}>
        <Form.Item name="kind" label={t('study.cards.kind')} extra={card ? undefined : t(`study.kinds.${kind ?? 'basic'}Help`)}>
          <Select disabled={!!card} options={CARD_KINDS.map((k) => ({ value: k, label: t(`study.kinds.${k}`) }))} />
        </Form.Item>

        {kind === 'basic' && (
          <>
            <Form.Item name="front" label={t('study.cards.front')} rules={required('study.cards.frontRequired')}>
              <Input.TextArea autoFocus maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} />
            </Form.Item>
            <Form.Item name="back" label={t('study.cards.back')} rules={required('study.cards.backRequired')}>
              <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} />
            </Form.Item>
          </>
        )}

        {(kind === 'multiple-choice' || kind === 'short-answer') && (
          <Form.Item name="question" label={t('study.cards.question')} rules={required('study.cards.questionRequired')}>
            <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} />
          </Form.Item>
        )}

        {kind === 'multiple-choice' && (
          <>
            <Form.List
              name="options"
              rules={[{
                validator: async (_, options: Values['options']) => {
                  if (!options || options.length < 2) throw new Error(t('study.cards.optionsMin'))
                  if (!options.some((o) => o?.correct)) throw new Error(t('study.cards.correctRequired'))
                },
              }]}
            >
              {(fields, { add, remove }, { errors }) => (
                <div className="mb-4 flex flex-col gap-2">
                  <span>{t('study.cards.options')}</span>
                  {fields.map((field, i) => (
                    <div key={field.key} className="flex items-center gap-2">
                      <Form.Item name={[field.name, 'correct']} valuePropName="checked" noStyle>
                        <Checkbox aria-label={t('study.cards.markCorrect', { n: i + 1 })} />
                      </Form.Item>
                      <Form.Item name={[field.name, 'text']} noStyle rules={required('study.cards.optionRequired')}>
                        <Input maxLength={4000} placeholder={t('study.cards.option', { n: i + 1 })} />
                      </Form.Item>
                      <Button type="text" icon={<DeleteOutlined />} disabled={fields.length <= 2} onClick={() => remove(field.name)} aria-label={t('common.delete')} />
                    </div>
                  ))}
                  <div style={{ color: token.colorError }}><Form.ErrorList errors={errors} /></div>
                  <Button type="dashed" icon={<PlusOutlined />} disabled={fields.length >= 10} onClick={() => add({ text: '' })}>
                    {t('study.cards.addOption')}
                  </Button>
                  <span className="text-xs opacity-60">{t('study.cards.optionsHelp')}</span>
                </div>
              )}
            </Form.List>
            <Form.Item name="explanation" label={t('study.cards.explanation')}>
              <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 6 }} />
            </Form.Item>
          </>
        )}

        {kind === 'short-answer' && (
          <>
            <Form.Item name="answer" label={t('study.cards.answer')} rules={required('study.cards.answerRequired')}>
              <Input maxLength={4000} />
            </Form.Item>
            <Form.Item name="accept" label={t('study.cards.accept')} extra={t('study.cards.acceptHelp')}>
              <Select mode="tags" open={false} />
            </Form.Item>
          </>
        )}

        {kind === 'explain' && (
          <>
            <Form.Item name="prompt" label={t('study.cards.prompt')} rules={required('study.cards.promptRequired')}>
              <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} />
            </Form.Item>
            <Form.Item name="keyPoints" label={t('study.cards.keyPoints')} extra={t('study.cards.keyPointsHelp')} rules={required('study.cards.keyPointsRequired')}>
              <Input.TextArea autoSize={{ minRows: 3, maxRows: 10 }} />
            </Form.Item>
          </>
        )}

        {pages.length > 0 && (
          <Form.Item name="sourcePageId" label={t('study.cards.sourcePage')}>
            <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={pages.map((p) => ({ value: p.pageId, label: p.title }))} />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
