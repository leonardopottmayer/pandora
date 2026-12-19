import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, InputNumber, Modal, Select, Switch } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { ACHIEVEMENT_LANGUAGES, RULE_FORMATS, type RuleProfileRequest } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites } from '../hooks/useCareer'
import { TechnologyPicker } from './TechnologyPicker'
import { optional } from '../lib/forms'

/** What the form opens with: a profile to edit, or the values of a new one (empty, or a copy). */
export type RuleProfileEditing = { id: string | null; values: Partial<RuleProfileRequest> }

/** A rule profile (spec §9.1): the rules Pandora checks plus free instructions. */
export function RuleProfileFormModal({ editing, onClose }: { editing: RuleProfileEditing | null; onClose: () => void }) {
  const { t, i18n } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<RuleProfileRequest>()
  const { save } = useCareerWrites(service.ruleProfiles)

  useEffect(() => {
    if (!editing) return
    form.resetFields()
    form.setFieldsValue({
      language: i18n.language.startsWith('pt') ? 'pt-BR' : 'en', achievementFormat: 'any', requireMetric: false, highlightTechnologyIds: [],
      ...editing.values,
    })
  }, [editing, form, i18n.language])

  async function submit(v: RuleProfileRequest) {
    try {
      await save.mutateAsync({
        id: editing?.id ?? undefined,
        body: {
          ...v, name: v.name.trim(), maxPages: v.maxPages ?? null, minAchievementsPerPosition: v.minAchievementsPerPosition ?? null,
          maxAchievementsPerPosition: v.maxAchievementsPerPosition ?? null, highlightTechnologyIds: v.highlightTechnologyIds ?? [],
          instructions: optional(v.instructions),
        },
      })
      message.success(t('career.saved'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  return (
    <Modal open={!!editing} title={t(editing?.id ? 'career.rules.editTitle' : 'career.rules.newTitle')} onCancel={onClose} onOk={() => form.submit()}
      okText={t('common.save')} cancelText={t('common.cancel')} okButtonProps={{ loading: save.isPending }} destroyOnHidden width={640}>
      <Form form={form} layout="vertical" onFinish={submit}>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-[1fr_180px]">
          <Form.Item name="name" label={t('career.rules.name')} rules={[{ required: true, whitespace: true, message: t('career.rules.nameRequired') }]}>
            <Input maxLength={100} placeholder={t('career.rules.namePlaceholder')} />
          </Form.Item>
          <Form.Item name="language" label={t('career.achievements.language')}>
            <Select options={ACHIEVEMENT_LANGUAGES.map((l) => ({ value: l, label: t(`career.achievements.languages.${l}`) }))} />
          </Form.Item>
        </div>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-3">
          <Form.Item name="maxPages" label={t('career.rules.maxPages')}><InputNumber min={1} max={10} className="w-full" /></Form.Item>
          <Form.Item name="minAchievementsPerPosition" label={t('career.rules.minPerPosition')}><InputNumber min={0} max={20} className="w-full" /></Form.Item>
          <Form.Item name="maxAchievementsPerPosition" label={t('career.rules.maxPerPosition')}><InputNumber min={1} max={20} className="w-full" /></Form.Item>
        </div>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="achievementFormat" label={t('career.rules.format')}>
            <Select options={RULE_FORMATS.map((f) => ({ value: f, label: t(`career.rules.formats.${f}`) }))} />
          </Form.Item>
          <Form.Item name="requireMetric" label={t('career.rules.requireMetric')} valuePropName="checked"><Switch /></Form.Item>
        </div>
        <Form.Item name="highlightTechnologyIds" label={t('career.rules.highlight')} extra={t('career.rules.highlightHelp')}>
          <TechnologyPicker />
        </Form.Item>
        <Form.Item name="instructions" label={t('career.rules.instructions')} extra={t('career.rules.instructionsHelp')}>
          <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
