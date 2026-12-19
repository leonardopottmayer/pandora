import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import { Form, Input, Select } from 'antd'
import { CREDENTIAL_KINDS, type CredentialDto, type CredentialKind } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites } from '../hooks/useCareer'
import { RecordFormModal } from './RecordFormModal'
import { DateField } from './fields'
import { endAfterStart, fromApiDate, optional, toApiDate } from '../lib/forms'

interface Values {
  kind: CredentialKind
  title: string
  institution?: string
  level?: string
  startDate?: Dayjs | null
  endDate?: Dayjs | null
  url?: string
  details?: string
}

export function CredentialFormModal({ open, credential, onClose }: { open: boolean; credential: CredentialDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.credentials)
  const c = credential
  return (
    <RecordFormModal<Values>
      open={open}
      width={640}
      title={t(c ? 'career.credentials.editTitle' : 'career.credentials.newTitle')}
      initialValues={c
        ? { kind: c.kind, title: c.title, institution: c.institution ?? undefined, level: c.level ?? undefined, startDate: fromApiDate(c.startDate),
            endDate: fromApiDate(c.endDate), url: c.url ?? undefined, details: c.details ?? undefined }
        : { kind: 'education' }}
      onSubmit={(v) => save.mutateAsync({
        id: c?.id,
        body: {
          kind: v.kind, title: v.title.trim(), institution: optional(v.institution), level: optional(v.level), startDate: toApiDate(v.startDate),
          endDate: toApiDate(v.endDate), url: optional(v.url), details: optional(v.details),
        },
      })}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <Form.Item name="kind" label={t('career.credentials.kind')} rules={[{ required: true }]}>
          <Select options={CREDENTIAL_KINDS.map((x) => ({ value: x, label: t(`career.credentialKinds.${x}`) }))} />
        </Form.Item>
        <Form.Item name="title" label={t('career.credentials.title')} rules={[{ required: true, whitespace: true, message: t('career.credentials.titleRequired') }]}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="institution" label={t('career.credentials.institution')}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="level" label={t('career.credentials.level')} extra={t('career.credentials.levelHelp')}>
          <Input maxLength={60} />
        </Form.Item>
        <DateField name="startDate" label={t('career.start')} />
        <DateField name="endDate" label={t('career.end')} dependencies={['startDate']} rules={[endAfterStart('startDate', t('career.endBeforeStart'))]} />
      </div>
      <Form.Item name="url" label={t('career.credentials.url')} rules={[{ type: 'url', message: t('career.urlInvalid') }]}>
        <Input maxLength={300} placeholder="https://" />
      </Form.Item>
      <Form.Item name="details" label={t('career.credentials.details')}>
        <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
      </Form.Item>
    </RecordFormModal>
  )
}
