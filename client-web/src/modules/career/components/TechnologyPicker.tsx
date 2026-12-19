import { useTranslation } from 'react-i18next'
import { App, Select } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useCreateTechnology, useTechnologies } from '../hooks/useCareer'

/**
 * Picks technologies by name. A name that is not on the list yet is created on the spot (the backend
 * returns the existing one when the name only differs in case).
 */
export function TechnologyPicker({ value, onChange, id }: { value?: string[]; onChange?: (ids: string[]) => void; id?: string }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data, isLoading } = useTechnologies()
  const create = useCreateTechnology()
  const known = new Set((data ?? []).map((x) => x.id))

  async function handleChange(values: string[]) {
    try {
      const ids = await Promise.all(values.map(async (v) => (known.has(v) ? v : (await create.mutateAsync(v.trim())).id)))
      onChange?.([...new Set(ids)])
    } catch (err) {
      message.error(toErrorMessage(err, t('career.technologies.saveError')))
    }
  }

  return (
    <Select
      id={id}
      mode="tags"
      value={value}
      onChange={handleChange}
      loading={isLoading || create.isPending}
      showSearch={{ optionFilterProp: 'label' }}
      tokenSeparators={[',']}
      placeholder={t('career.technologies.pickPlaceholder')}
      options={(data ?? []).map((x) => ({ value: x.id, label: x.name }))}
    />
  )
}
