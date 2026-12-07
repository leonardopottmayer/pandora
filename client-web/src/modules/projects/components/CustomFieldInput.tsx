import { useTranslation } from 'react-i18next'
import { DatePicker, Form, Input, InputNumber, Select, Switch } from 'antd'
import type { Rule } from 'antd/es/form'
import { useAuth } from '@/modules/identity/context/auth-context'
import type { CustomFieldDto } from '../models'
import type { CustomFormValue, TypeField } from '../lib/customFields'

interface CustomFieldInputProps {
  field: CustomFieldDto
  value?: CustomFormValue
  onChange?: (value: CustomFormValue) => void
  disabled?: boolean
  /** From Form.Item, so its label points at the input. */
  id?: string
}

/** The antd input for one custom field's type; works as a Form.Item child (value/onChange). */
export function CustomFieldInput({ field, value, onChange, disabled, id }: CustomFieldInputProps) {
  const { config } = field
  const common = { id, value: value as never, onChange: onChange as never, disabled, className: 'w-full' }

  switch (field.type) {
    case 'long-text':
      return <Input.TextArea {...common} autoSize={{ minRows: 2, maxRows: 8 }} maxLength={10000} onChange={(e) => onChange?.(e.target.value)} />
    case 'number':
    case 'decimal':
      return <InputNumber {...common} min={config.min} max={config.max} precision={field.type === 'number' ? 0 : undefined} />
    case 'date':
      return <DatePicker {...common} format="DD/MM/YYYY" />
    case 'date-time':
      return <DatePicker {...common} showTime={{ format: 'HH:mm' }} format="DD/MM/YYYY HH:mm" />
    case 'boolean':
      return <Switch id={id} checked={!!value} onChange={onChange} disabled={disabled} />
    case 'single-select':
    case 'multi-select':
      return (
        <Select
          {...common}
          allowClear
          mode={field.type === 'multi-select' ? 'multiple' : undefined}
          showSearch={{ optionFilterProp: 'label' }}
          options={(config.options ?? []).map((o) => ({ value: o.id, label: o.label }))}
          // The option's color is the user's choice, not a token.
          optionRender={(o) => {
            const option = config.options?.find((x) => x.id === o.value)
            return (
              <span className="flex items-center gap-2">
                {option?.color && <span aria-hidden className="inline-block h-2 w-2 rounded-full" style={{ background: option.color }} />}
                {option?.label}
              </span>
            )
          }}
        />
      )
    case 'user':
      return <MemberSelect {...common} />
    case 'url':
      return <Input {...common} type="url" maxLength={2000} onChange={(e) => onChange?.(e.target.value)} />
    default:
      return <Input {...common} maxLength={config.maxLength ?? 255} onChange={(e) => onChange?.(e.target.value)} />
  }
}

/** A project member. The only member for now is the current user; a stored id of anyone else shows as is. */
function MemberSelect({ value, ...props }: { id?: string; value?: string; onChange?: (id: string | undefined) => void; disabled?: boolean; className?: string }) {
  const { user } = useAuth()
  return (
    <Select
      {...props}
      value={value}
      allowClear
      options={[
        ...(user ? [{ value: user.id, label: user.name }] : []),
        ...(value && value !== user?.id ? [{ value, label: value }] : []),
      ]}
    />
  )
}

/** A type's custom field as a Form.Item under `custom.{fieldId}`, required when the type says so. */
export function CustomFieldItem({ tf, disabled }: { tf: TypeField; disabled?: boolean }) {
  const { t } = useTranslation()
  const rules: Rule[] = []
  if (tf.isRequired) rules.push({ required: true, message: t('projects.customFields.required', { name: tf.field.name }) })
  if (tf.field.type === 'url') rules.push({ type: 'url', message: t('projects.customFields.invalidUrl') })
  return (
    <Form.Item
      name={['custom', tf.field.id]}
      label={tf.field.name}
      rules={rules}
      className={tf.field.type === 'long-text' ? 'sm:col-span-2' : undefined}
    >
      <CustomFieldInput field={tf.field} disabled={disabled} />
    </Form.Item>
  )
}
