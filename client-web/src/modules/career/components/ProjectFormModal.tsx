import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import { Form, Input, Select } from 'antd'
import type { ProjectDto } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites, useCompanies, usePositions } from '../hooks/useCareer'
import { NotesPageField } from './NotesPageField'
import { RecordFormModal } from './RecordFormModal'
import { TechnologyPicker } from './TechnologyPicker'
import { DateField } from './fields'
import { endAfterStart, fromApiDate, optional, toApiDate } from '../lib/forms'

interface Values {
  name: string
  positionId?: string | null
  role?: string
  context?: string
  summary?: string
  impact?: string
  startDate?: Dayjs | null
  endDate?: Dayjs | null
  url?: string
  repositoryUrl?: string
  notesPageId?: string | null
  technologyIds?: string[]
}

const text = (s: string | null) => s ?? undefined

export function ProjectFormModal({ open, project, positionId, onClose }: { open: boolean; project: ProjectDto | null; positionId?: string; onClose: () => void }) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.projects)
  const positions = usePositions()
  const companies = useCompanies()
  const companyName = new Map((companies.data ?? []).map((c) => [c.id, c.name]))
  const p = project
  return (
    <RecordFormModal<Values>
      open={open}
      width={720}
      title={t(p ? 'career.projects.editTitle' : 'career.projects.newTitle')}
      initialValues={p
        ? {
            ...p, role: text(p.role), context: text(p.context), summary: text(p.summary), impact: text(p.impact), url: text(p.url),
            repositoryUrl: text(p.repositoryUrl), startDate: fromApiDate(p.startDate), endDate: fromApiDate(p.endDate),
          }
        : { positionId: positionId ?? null, technologyIds: [] }}
      onSubmit={(v) => save.mutateAsync({
        id: p?.id,
        body: {
          positionId: v.positionId ?? null, name: v.name.trim(), role: optional(v.role), context: optional(v.context), summary: optional(v.summary),
          impact: optional(v.impact), startDate: toApiDate(v.startDate), endDate: toApiDate(v.endDate), url: optional(v.url),
          repositoryUrl: optional(v.repositoryUrl), notesPageId: v.notesPageId ?? null, technologyIds: v.technologyIds ?? [],
        },
      })}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <Form.Item name="name" label={t('career.projects.name')} rules={[{ required: true, whitespace: true, message: t('career.projects.nameRequired') }]}>
          <Input maxLength={120} />
        </Form.Item>
        <Form.Item name="positionId" label={t('career.positions.position')} extra={t('career.projects.positionHelp')}>
          <Select
            allowClear
            loading={positions.isLoading}
            showSearch={{ optionFilterProp: 'label' }}
            placeholder={t('career.projects.personal')}
            options={(positions.data ?? []).map((x) => ({ value: x.id, label: `${x.title} · ${companyName.get(x.companyId) ?? ''}` }))}
          />
        </Form.Item>
        <DateField name="startDate" label={t('career.start')} extra={t('career.projects.datesHelp')} />
        <DateField name="endDate" label={t('career.end')} dependencies={['startDate']} rules={[endAfterStart('startDate', t('career.endBeforeStart'))]} />
      </div>
      <Form.Item name="role" label={t('career.projects.role')}>
        <Input maxLength={120} />
      </Form.Item>
      <Form.Item name="technologyIds" label={t('career.technologies.label')}>
        <TechnologyPicker />
      </Form.Item>
      <details open={!!(p?.context || p?.summary || p?.impact || p?.url || p?.repositoryUrl || p?.notesPageId) || undefined}>
        <summary className="mb-3 w-fit cursor-pointer select-none text-sm">{t('career.projects.more')}</summary>
        <Form.Item name="context" label={t('career.projects.context')}>
          <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
        </Form.Item>
        <Form.Item name="summary" label={t('career.summary')}>
          <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
        </Form.Item>
        <Form.Item name="impact" label={t('career.projects.impact')} extra={t('career.projects.impactHelp')}>
          <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
        </Form.Item>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="url" label={t('career.projects.url')} rules={[{ type: 'url', message: t('career.urlInvalid') }]}>
            <Input maxLength={300} placeholder="https://" />
          </Form.Item>
          <Form.Item name="repositoryUrl" label={t('career.projects.repositoryUrl')} rules={[{ type: 'url', message: t('career.urlInvalid') }]}>
            <Input maxLength={300} placeholder="https://" />
          </Form.Item>
        </div>
        <Form.Item name="notesPageId" label={t('career.notes.label')} extra={t('career.notes.help')}>
          <NotesPageField titleField="name" />
        </Form.Item>
      </details>
    </RecordFormModal>
  )
}
