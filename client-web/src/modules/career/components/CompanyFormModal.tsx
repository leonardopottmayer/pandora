import { useTranslation } from 'react-i18next'
import { Form, Input } from 'antd'
import type { CompanyDto } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites } from '../hooks/useCareer'
import { NotesPageField } from './NotesPageField'
import { RecordFormModal } from './RecordFormModal'
import { optional } from '../lib/forms'

interface Values {
  name: string
  website?: string
  location?: string
  notesPageId?: string | null
}

export function CompanyFormModal({ open, company, onClose }: { open: boolean; company: CompanyDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.companies)
  return (
    <RecordFormModal<Values>
      open={open}
      title={t(company ? 'career.companies.editTitle' : 'career.companies.newTitle')}
      initialValues={company ? { name: company.name, website: company.website ?? undefined, location: company.location ?? undefined, notesPageId: company.notesPageId } : {}}
      onSubmit={(v) => save.mutateAsync({ id: company?.id, body: { name: v.name.trim(), website: optional(v.website), location: optional(v.location), notesPageId: v.notesPageId ?? null } })}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <>
        <Form.Item name="name" label={t('career.companies.name')} rules={[{ required: true, whitespace: true, message: t('career.companies.nameRequired') }]}>
          <Input maxLength={120} />
        </Form.Item>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="website" label={t('career.companies.website')} rules={[{ type: 'url', message: t('career.urlInvalid') }]}>
            <Input maxLength={300} placeholder="https://" />
          </Form.Item>
          <Form.Item name="location" label={t('career.location')}>
            <Input maxLength={120} />
          </Form.Item>
        </div>
        <Form.Item name="notesPageId" label={t('career.notes.label')} extra={t('career.notes.help')}>
          <NotesPageField titleField="name" />
        </Form.Item>
      </>
    </RecordFormModal>
  )
}
