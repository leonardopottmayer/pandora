import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import { Form, Input, Select } from 'antd'
import { EMPLOYMENT_TYPES, WORK_MODES, type EmploymentType, type PositionDto, type WorkMode } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites, useCompanies } from '../hooks/useCareer'
import { NotesPageField } from './NotesPageField'
import { RecordFormModal } from './RecordFormModal'
import { TechnologyPicker } from './TechnologyPicker'
import { DateField } from './fields'
import { endAfterStart, fromApiDate, optional, toApiDate } from '../lib/forms'

interface Values {
  companyId: string
  title: string
  employmentType: EmploymentType
  workMode?: WorkMode | null
  startDate: Dayjs
  endDate?: Dayjs | null
  summary?: string
  notesPageId?: string | null
  technologyIds?: string[]
}

export function PositionFormModal({ open, position, companyId, onClose }: { open: boolean; position: PositionDto | null; companyId?: string; onClose: () => void }) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.positions)
  const companies = useCompanies()
  const p = position
  return (
    <RecordFormModal<Values>
      open={open}
      width={640}
      title={t(p ? 'career.positions.editTitle' : 'career.positions.newTitle')}
      initialValues={p
        ? { ...p, workMode: p.workMode, startDate: fromApiDate(p.startDate), endDate: fromApiDate(p.endDate), summary: p.summary ?? undefined }
        : { companyId, employmentType: 'clt', technologyIds: [] }}
      onSubmit={(v) => save.mutateAsync({
        id: p?.id,
        body: {
          companyId: v.companyId, title: v.title.trim(), employmentType: v.employmentType, workMode: v.workMode ?? null,
          startDate: toApiDate(v.startDate)!, endDate: toApiDate(v.endDate), summary: optional(v.summary), notesPageId: v.notesPageId ?? null,
          technologyIds: v.technologyIds ?? [],
        },
      })}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <Form.Item name="title" label={t('career.positions.title')} rules={[{ required: true, whitespace: true, message: t('career.positions.titleRequired') }]}>
          <Input maxLength={120} />
        </Form.Item>
        <Form.Item name="companyId" label={t('career.companies.company')} rules={[{ required: true, message: t('career.positions.companyRequired') }]}>
          <Select loading={companies.isLoading} showSearch={{ optionFilterProp: 'label' }} options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))} />
        </Form.Item>
        <DateField name="startDate" label={t('career.start')} required message={t('career.startRequired')} />
        <DateField name="endDate" label={t('career.end')} extra={t('career.positions.endHelp')} dependencies={['startDate']} rules={[endAfterStart('startDate', t('career.endBeforeStart'))]} />
        <Form.Item name="employmentType" label={t('career.positions.employmentType')} rules={[{ required: true }]}>
          <Select options={EMPLOYMENT_TYPES.map((x) => ({ value: x, label: t(`career.employmentTypes.${x}`) }))} />
        </Form.Item>
        <Form.Item name="workMode" label={t('career.positions.workMode')}>
          <Select allowClear options={WORK_MODES.map((x) => ({ value: x, label: t(`career.workModes.${x}`) }))} />
        </Form.Item>
      </div>
      <Form.Item name="technologyIds" label={t('career.technologies.label')}>
        <TechnologyPicker />
      </Form.Item>
      <details open={!!(p?.summary || p?.notesPageId) || undefined}>
        <summary className="mb-3 w-fit cursor-pointer select-none text-sm">{t('career.summaryAndNotes')}</summary>
        <Form.Item name="summary" label={t('career.summary')}>
          <Input.TextArea maxLength={2000} autoSize={{ minRows: 3, maxRows: 8 }} />
        </Form.Item>
        <Form.Item name="notesPageId" label={t('career.notes.label')} extra={t('career.notes.help')}>
          <NotesPageField titleField="title" />
        </Form.Item>
      </details>
    </RecordFormModal>
  )
}

