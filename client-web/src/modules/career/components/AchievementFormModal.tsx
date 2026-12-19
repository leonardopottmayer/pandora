import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Form, Input, Modal, Segmented, Select, Typography } from 'antd'
import { BulbOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { formatDate } from '@/modules/finances/lib/format'
import { ACHIEVEMENT_LANGUAGES, type AchievementDto, type AchievementFormat, type AchievementLanguage } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites, useCompanies, useLogEntries, usePositions, useProjects, useWriteAchievement } from '../hooks/useCareer'
import { TechnologyPicker } from './TechnologyPicker'
import { optional } from '../lib/forms'

interface Values {
  title: string
  format: AchievementFormat
  language: AchievementLanguage
  positionId?: string
  projectId?: string
  situation?: string
  task?: string
  action?: string
  result?: string
  metric?: string
  text: string
  technologyIds?: string[]
  logEntryIds?: string[]
  notes?: string
}

const NO_FILTER = {}

/** What the form opens with: an achievement to edit, or a new one (optionally from a log entry). */
export type AchievementEditing = { item: AchievementDto } | { item: null; fromLogEntryId?: string }

/**
 * The achievement form (spec §8): STAR, XYZ or free, the finished text, technologies and source log entries, with
 * "Write with AI" (a proposal the user edits; nothing is saved until Save) and a static writing guide beside it.
 */
export function AchievementFormModal({ editing, onClose }: { editing: AchievementEditing | null; onClose: () => void }) {
  const { t, i18n } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<Values>()
  const format = Form.useWatch('format', form) ?? 'star'
  const { save } = useCareerWrites(service.achievements)
  const write = useWriteAchievement()
  const [missing, setMissing] = useState<string[]>([])
  const positions = usePositions()
  const companies = useCompanies()
  const projects = useProjects()
  const entries = useLogEntries(NO_FILTER)

  useEffect(() => {
    if (!editing) return
    form.resetFields()
    const a = editing.item
    if (a) {
      form.setFieldsValue({
        title: a.title, format: a.format, language: a.language, positionId: a.positionId ?? undefined, projectId: a.projectId ?? undefined,
        situation: a.situation ?? undefined, task: a.task ?? undefined, action: a.action ?? undefined, result: a.result ?? undefined,
        metric: a.metric ?? undefined, text: a.text, technologyIds: a.technologyIds, logEntryIds: a.logEntryIds,
      })
    } else {
      const source = editing.fromLogEntryId ? entries.data?.find((e) => e.id === editing.fromLogEntryId) : undefined
      form.setFieldsValue({
        format: 'star', language: i18n.language.startsWith('pt') ? 'pt-BR' : 'en',
        logEntryIds: editing.fromLogEntryId ? [editing.fromLogEntryId] : [],
        projectId: source?.projectId ?? undefined, positionId: source?.positionId ?? undefined, technologyIds: source?.technologyIds ?? [],
      })
    }
    // Only on open: the values must not reset while the user types.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [editing])

  async function writeWithAi() {
    const v = form.getFieldsValue()
    try {
      const p = await write.mutateAsync({
        format: v.format, language: v.language, logEntryIds: v.logEntryIds ?? [], projectId: v.projectId ?? null,
        positionId: v.positionId ?? null, notes: optional(v.notes),
      })
      form.setFieldsValue({
        title: p.title, situation: p.situation ?? undefined, task: p.task ?? undefined, action: p.action ?? undefined,
        result: p.result ?? undefined, metric: p.metric ?? undefined, text: p.text,
      })
      setMissing(p.missing)
    } catch (err) {
      message.error(toErrorMessage(err, t('career.achievements.writeError')))
    }
  }

  async function submit(v: Values) {
    const star = v.format === 'star'
    const structured = v.format !== 'free'
    try {
      await save.mutateAsync({
        id: editing?.item?.id,
        body: {
          title: v.title.trim(), format: v.format, language: v.language, positionId: v.positionId ?? null, projectId: v.projectId ?? null,
          situation: star ? optional(v.situation) : null, task: star ? optional(v.task) : null,
          action: structured ? optional(v.action) : null, result: structured ? optional(v.result) : null,
          metric: optional(v.metric), text: v.text.trim(), technologyIds: v.technologyIds ?? [], logEntryIds: v.logEntryIds ?? [],
        },
      })
      message.success(t('career.saved'))
      close()
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  const close = () => {
    setMissing([])
    onClose()
  }
  const company = (id: string) => companies.data?.find((c) => c.id === id)?.name ?? ''
  const area = (name: keyof Values, label: string, extra?: string) => (
    <Form.Item name={name} label={label} extra={extra}><Input.TextArea maxLength={2000} autoSize={{ minRows: 1, maxRows: 5 }} /></Form.Item>
  )

  return (
    <Modal
      open={!!editing}
      width={1000}
      title={t(editing?.item ? 'career.achievements.editTitle' : 'career.achievements.newTitle')}
      onCancel={close}
      onOk={() => form.submit()}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: save.isPending }}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_260px]">
        <Form form={form} layout="vertical" onFinish={submit}>
          <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
            <Form.Item name="format" label={t('career.achievements.format')}>
              <Segmented block options={(['star', 'xyz', 'free'] as const).map((f) => ({ value: f, label: t(`career.achievements.formats.${f}`) }))} />
            </Form.Item>
            <Form.Item name="language" label={t('career.achievements.language')}>
              <Select options={ACHIEVEMENT_LANGUAGES.map((l) => ({ value: l, label: t(`career.achievements.languages.${l}`) }))} />
            </Form.Item>
            <Form.Item name="positionId" label={t('career.positions.position')}>
              <Select allowClear showSearch={{ optionFilterProp: 'label' }}
                options={(positions.data ?? []).map((p) => ({ value: p.id, label: `${p.title} · ${company(p.companyId)}` }))} />
            </Form.Item>
            <Form.Item name="projectId" label={t('career.projects.project')}>
              <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={(projects.data ?? []).map((p) => ({ value: p.id, label: p.name }))} />
            </Form.Item>
          </div>
          <Form.Item name="logEntryIds" label={t('career.achievements.sources')} extra={t('career.achievements.sourcesHelp')}>
            <Select mode="multiple" allowClear showSearch={{ optionFilterProp: 'label' }} loading={entries.isLoading}
              options={(entries.data ?? []).map((e) => ({ value: e.id, label: `${formatDate(e.occurredOn)} · ${e.text.slice(0, 90)}` }))} />
          </Form.Item>
          <Form.Item name="notes" label={t('career.achievements.notes')} extra={t('career.achievements.notesHelp')}>
            <Input.TextArea maxLength={4000} autoSize={{ minRows: 1, maxRows: 4 }} />
          </Form.Item>
          <Button icon={<BulbOutlined />} loading={write.isPending} onClick={writeWithAi} className="mb-4">{t('career.achievements.writeWithAi')}</Button>
          {missing.length > 0 && (
            <Alert type="warning" showIcon className="mb-4" title={t('career.achievements.missing')}
              description={<ul className="m-0 pl-4">{missing.map((m) => <li key={m}>{m}</li>)}</ul>} />
          )}

          <Form.Item name="title" label={t('career.achievements.title')} rules={[{ required: true, whitespace: true, message: t('career.achievements.titleRequired') }]}>
            <Input maxLength={200} />
          </Form.Item>
          {format === 'star' && (
            <>
              {area('situation', t('career.achievements.situation'))}
              {area('task', t('career.achievements.task'))}
              {area('action', t('career.achievements.action'))}
              {area('result', t('career.achievements.result'))}
            </>
          )}
          {format === 'xyz' && (
            <>
              {area('result', t('career.achievements.xyzX'))}
              {area('action', t('career.achievements.xyzZ'))}
            </>
          )}
          <Form.Item name="metric" label={format === 'xyz' ? t('career.achievements.xyzY') : t('career.achievements.metric')} extra={t('career.achievements.metricHelp')}>
            <Input maxLength={200} />
          </Form.Item>
          <Form.Item name="text" label={t('career.achievements.text')} extra={t('career.achievements.textHelp')}
            rules={[{ required: true, whitespace: true, message: t('career.achievements.textRequired') }]}>
            <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
          </Form.Item>
          <Form.Item name="technologyIds" label={t('career.technologies.label')}>
            <TechnologyPicker />
          </Form.Item>
        </Form>

        <aside className="text-sm" aria-label={t('career.achievements.guideTitle')}>
          <Typography.Title level={5}>{t('career.achievements.guideTitle')}</Typography.Title>
          {(['star', 'xyz', 'verbs', 'numbers'] as const).map((k) => (
            <div key={k} className="mb-3">
              <Typography.Text strong>{t(`career.achievements.guide.${k}Title`)}</Typography.Text>
              <Typography.Paragraph type="secondary" className="mb-0">{t(`career.achievements.guide.${k}`)}</Typography.Paragraph>
            </div>
          ))}
        </aside>
      </div>
    </Modal>
  )
}
