import { useTranslation } from 'react-i18next'
import { Form, Input, Select } from 'antd'
import { TECHNOLOGY_CATEGORIES, type TechnologyCategory, type TechnologyDto } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites } from '../hooks/useCareer'
import { RecordFormModal } from './RecordFormModal'

interface Values {
  name: string
  category: TechnologyCategory
}

export function TechnologyFormModal({ open, technology, onClose }: { open: boolean; technology: TechnologyDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.technologies)
  return (
    <RecordFormModal<Values>
      open={open}
      title={t(technology ? 'career.technologies.editTitle' : 'career.technologies.newTitle')}
      initialValues={technology ? { name: technology.name, category: technology.category } : { category: 'other' }}
      onSubmit={(v) => save.mutateAsync({ id: technology?.id, body: { name: v.name.trim(), category: v.category } })}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <Form.Item name="name" label={t('career.technologies.name')} rules={[{ required: true, whitespace: true, message: t('career.technologies.nameRequired') }]}>
        <Input maxLength={60} />
      </Form.Item>
      <Form.Item name="category" label={t('career.technologies.category')} rules={[{ required: true }]}>
        <Select options={TECHNOLOGY_CATEGORIES.map((x) => ({ value: x, label: t(`career.technologyCategories.${x}`) }))} />
      </Form.Item>
    </RecordFormModal>
  )
}
