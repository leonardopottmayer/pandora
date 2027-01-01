import { useTranslation } from 'react-i18next'
import { Select } from 'antd'
import { useCollections } from '../hooks/useCollections'

interface CollectionPickerProps {
  value?: string[]
  onChange?: (value: string[]) => void
  disabled?: boolean
  placeholder?: string
  className?: string
  'aria-label'?: string
}

/** Picks any of the user's collections (returns their ids). Full width unless given a className. */
export function CollectionPicker({ value, onChange, disabled, placeholder, className, 'aria-label': ariaLabel }: CollectionPickerProps) {
  const { t } = useTranslation()
  const { data: collections, isLoading } = useCollections()

  return (
    <Select
      mode="multiple"
      className={className}
      style={className ? undefined : { width: '100%' }}
      aria-label={ariaLabel}
      disabled={disabled}
      loading={isLoading}
      allowClear
      placeholder={placeholder ?? t('finances.collections.selectPlaceholder')}
      value={value}
      onChange={onChange}
      optionFilterProp="label"
      options={(collections ?? []).map((c) => ({ value: c.id, label: c.name }))}
    />
  )
}
