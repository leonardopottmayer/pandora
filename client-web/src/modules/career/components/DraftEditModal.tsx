import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import { Form, Input, Select } from 'antd'
import {
  CREDENTIAL_KINDS, EMPLOYMENT_TYPES, LOG_ENTRY_KINDS, WORK_MODES, type CompanyDto, type DraftDto, type PositionDto, type ProjectDto,
} from '../models'
import { useDraftActions } from '../hooks/useCareer'
import { RecordFormModal } from './RecordFormModal'
import { DateField } from './fields'
import { endAfterStart, fromApiDate, optional, toApiDate } from '../lib/forms'

/** A parent picked in the form: an existing record's id, or `ref:<key>` for a draft of the same import. */
const REF = 'ref:'
const toParent = (id: string | null, ref: string | null) => id ?? (ref ? REF + ref : undefined)
const fromParent = (value: string | undefined) => value?.startsWith(REF)
  ? { id: null, ref: value.slice(REF.length) }
  : { id: value ?? null, ref: null }

type Values = Record<string, string | Dayjs | null | undefined>

interface DraftEditModalProps {
  draft: DraftDto | null
  /** The other drafts of the same import, which a position or project can point at. */
  siblings: DraftDto[]
  companies: CompanyDto[]
  positions: PositionDto[]
  projects: ProjectDto[]
  onClose: () => void
}

/** Edits a draft's fields before it is approved; technologies and the rest of the payload are kept. */
export function DraftEditModal({ draft, siblings, companies, positions, projects, onClose }: DraftEditModalProps) {
  const { t } = useTranslation()
  const { update } = useDraftActions()
  const text = (name: string, label: string, max: number, required = false) => (
    <Form.Item name={name} label={label} rules={required ? [{ required: true, whitespace: true, message: t('career.inbox.fieldRequired') }] : []}>
      <Input maxLength={max} />
    </Form.Item>
  )
  const area = (name: string, label: string) => (
    <Form.Item name={name} label={label} className="sm:col-span-2"><Input.TextArea rows={2} maxLength={2000} /></Form.Item>
  )
  const period = (
    <>
      <DateField name="startDate" label={t('career.start')} />
      <DateField name="endDate" label={t('career.end')} dependencies={['startDate']} rules={[endAfterStart('startDate', t('career.endBeforeStart'))]} />
    </>
  )

  const draftsOf = (kind: DraftDto['kind']) => siblings.filter((d) => d.kind === kind && d.ref && d.status !== 'rejected')
  const label = (d: DraftDto) => ('name' in d.payload && d.payload.name) || ('title' in d.payload && d.payload.title) || d.ref

  let initial: Values = {}
  let fields = null
  let toPayload: (v: Values) => DraftDto['payload'] = () => ({}) as DraftDto['payload']
  const s = (v: Values, k: string) => optional(v[k] as string | undefined)
  const date = (v: Values, k: string) => toApiDate(v[k] as Dayjs | null | undefined)

  if (draft?.kind === 'company') {
    const p = draft.payload
    initial = { name: p.name ?? undefined, website: p.website ?? undefined, location: p.location ?? undefined }
    fields = <>{text('name', t('career.companies.name'), 120, true)}{text('website', t('career.companies.website'), 300)}{text('location', t('career.location'), 120)}</>
    toPayload = (v) => ({ ...p, name: s(v, 'name'), website: s(v, 'website'), location: s(v, 'location') })
  } else if (draft?.kind === 'position') {
    const p = draft.payload
    initial = { parent: toParent(p.companyId, p.companyRef), title: p.title ?? undefined, employmentType: p.employmentType ?? 'other',
      workMode: p.workMode ?? undefined, startDate: fromApiDate(p.startDate), endDate: fromApiDate(p.endDate), summary: p.summary ?? undefined }
    fields = (
      <>
        <Form.Item name="parent" label={t('career.positions.company')} rules={[{ required: true, message: t('career.inbox.parentRequired') }]}>
          <Select showSearch={{ optionFilterProp: 'label' }} options={[
            ...draftsOf('company').map((d) => ({ value: REF + d.ref, label: `${label(d)} (${t('career.inbox.fromImport')})` })),
            ...companies.map((c) => ({ value: c.id, label: c.name })),
          ]} />
        </Form.Item>
        {text('title', t('career.positions.title'), 120, true)}
        <Form.Item name="employmentType" label={t('career.positions.employmentType')}>
          <Select options={EMPLOYMENT_TYPES.map((x) => ({ value: x, label: t(`career.employmentTypes.${x}`) }))} />
        </Form.Item>
        <Form.Item name="workMode" label={t('career.positions.workMode')}>
          <Select allowClear options={WORK_MODES.map((x) => ({ value: x, label: t(`career.workModes.${x}`) }))} />
        </Form.Item>
        <DateField name="startDate" label={t('career.start')} required message={t('career.startRequired')} />
        <DateField name="endDate" label={t('career.end')} dependencies={['startDate']} rules={[endAfterStart('startDate', t('career.endBeforeStart'))]} />
        {area('summary', t('career.positions.summary'))}
      </>
    )
    toPayload = (v) => {
      const parent = fromParent(v.parent as string | undefined)
      return { ...p, companyId: parent.id, companyRef: parent.ref, title: s(v, 'title'), employmentType: (v.employmentType as typeof p.employmentType) ?? 'other',
        workMode: (v.workMode as typeof p.workMode) ?? null, startDate: date(v, 'startDate'), endDate: date(v, 'endDate'), summary: s(v, 'summary') }
    }
  } else if (draft?.kind === 'project') {
    const p = draft.payload
    initial = { parent: toParent(p.positionId, p.positionRef), name: p.name ?? undefined, role: p.role ?? undefined, context: p.context ?? undefined,
      summary: p.summary ?? undefined, impact: p.impact ?? undefined, startDate: fromApiDate(p.startDate), endDate: fromApiDate(p.endDate) }
    fields = (
      <>
        <Form.Item name="parent" label={t('career.projects.position')} extra={t('career.inbox.personalHint')}>
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={[
            ...draftsOf('position').map((d) => ({ value: REF + d.ref, label: `${label(d)} (${t('career.inbox.fromImport')})` })),
            ...positions.map((x) => ({ value: x.id, label: `${x.title} · ${companies.find((c) => c.id === x.companyId)?.name ?? ''}` })),
          ]} />
        </Form.Item>
        {text('name', t('career.projects.name'), 120, true)}
        {text('role', t('career.projects.role'), 120)}
        {period}
        {area('context', t('career.projects.context'))}
        {area('summary', t('career.projects.summary'))}
        {area('impact', t('career.projects.impact'))}
      </>
    )
    toPayload = (v) => {
      const parent = fromParent(v.parent as string | undefined)
      return { ...p, positionId: parent.id, positionRef: parent.ref, name: s(v, 'name'), role: s(v, 'role'), context: s(v, 'context'),
        summary: s(v, 'summary'), impact: s(v, 'impact'), startDate: date(v, 'startDate'), endDate: date(v, 'endDate') }
    }
  } else if (draft?.kind === 'credential') {
    const p = draft.payload
    initial = { kind: p.kind ?? 'course', title: p.title ?? undefined, institution: p.institution ?? undefined, level: p.level ?? undefined,
      startDate: fromApiDate(p.startDate), endDate: fromApiDate(p.endDate) }
    fields = (
      <>
        <Form.Item name="kind" label={t('career.credentials.kind')}>
          <Select options={CREDENTIAL_KINDS.map((x) => ({ value: x, label: t(`career.credentialKinds.${x}`) }))} />
        </Form.Item>
        {text('title', t('career.credentials.title'), 200, true)}
        {text('institution', t('career.credentials.institution'), 200)}
        {text('level', t('career.credentials.level'), 60)}
        {period}
      </>
    )
    toPayload = (v) => ({ ...p, kind: (v.kind as typeof p.kind) ?? 'course', title: s(v, 'title'), institution: s(v, 'institution'), level: s(v, 'level'),
      startDate: date(v, 'startDate'), endDate: date(v, 'endDate') })
  } else if (draft?.kind === 'log-entry') {
    const p = draft.payload
    initial = { occurredOn: fromApiDate(p.occurredOn), kind: p.kind ?? 'note', projectId: p.projectId ?? undefined, text: p.text ?? undefined }
    fields = (
      <>
        <DateField name="occurredOn" label={t('career.log.date')} required message={t('career.inbox.fieldRequired')} />
        <Form.Item name="kind" label={t('career.log.kind')}>
          <Select options={LOG_ENTRY_KINDS.map((x) => ({ value: x, label: t(`career.logKinds.${x}`) }))} />
        </Form.Item>
        <Form.Item name="projectId" label={t('career.log.project')} className="sm:col-span-2">
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={projects.map((x) => ({ value: x.id, label: x.name }))} />
        </Form.Item>
        <Form.Item name="text" label={t('career.log.text')} className="sm:col-span-2" rules={[{ required: true, whitespace: true, message: t('career.inbox.fieldRequired') }]}>
          <Input.TextArea rows={4} maxLength={4000} />
        </Form.Item>
      </>
    )
    toPayload = (v) => ({ ...p, occurredOn: date(v, 'occurredOn'), kind: (v.kind as typeof p.kind) ?? 'note',
      projectId: (v.projectId as string | undefined) ?? null, text: s(v, 'text') })
  }

  return (
    <RecordFormModal<Values>
      open={!!draft}
      width={640}
      title={t('career.inbox.editTitle')}
      initialValues={initial}
      onSubmit={(v) => update.mutateAsync({ id: draft!.id, payload: toPayload(v) })}
      onClose={onClose}
      pending={update.isPending}
      saved={t('career.saved')}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">{fields}</div>
    </RecordFormModal>
  )
}
