import { useTranslation } from 'react-i18next'
import { Form, Input, Select } from 'antd'
import { LOG_ENTRY_KINDS } from '../models'
import { useProjects } from '../hooks/useCareer'
import { TechnologyPicker } from './TechnologyPicker'
import { DateField } from './fields'

/** The fields of a log entry, shared by the quick form and the edit modal. The position comes from the project. */
export function LogEntryFields() {
  const { t } = useTranslation()
  const projects = useProjects()
  return (
    <>
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-3">
        <DateField name="occurredOn" label={t('career.log.date')} required message={t('career.log.dateRequired')} />
        <Form.Item name="kind" label={t('career.log.kind')} rules={[{ required: true }]}>
          <Select options={LOG_ENTRY_KINDS.map((x) => ({ value: x, label: t(`career.logKinds.${x}`) }))} />
        </Form.Item>
        <Form.Item name="projectId" label={t('career.projects.project')}>
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} loading={projects.isLoading} options={(projects.data ?? []).map((p) => ({ value: p.id, label: p.name }))} />
        </Form.Item>
      </div>
      <Form.Item name="text" label={t('career.log.text')} rules={[{ required: true, whitespace: true, message: t('career.log.textRequired') }]}>
        <Input.TextArea maxLength={4000} autoSize={{ minRows: 2, maxRows: 8 }} placeholder={t('career.log.textPlaceholder')} />
      </Form.Item>
      <Form.Item name="technologyIds" label={t('career.technologies.label')}>
        <TechnologyPicker />
      </Form.Item>
    </>
  )
}
