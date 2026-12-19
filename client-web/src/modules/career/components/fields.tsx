import type { ReactNode } from 'react'
import { DatePicker, Form, type FormItemProps } from 'antd'

/** A date field in the app's format. */
export function DateField({ name, label, required, message, extra, rules = [], dependencies }: {
  name: string
  label: ReactNode
  required?: boolean
  message?: string
  extra?: ReactNode
  rules?: FormItemProps['rules']
  dependencies?: string[]
}) {
  return (
    <Form.Item name={name} label={label} extra={extra} dependencies={dependencies} rules={[...(required ? [{ required: true, message }] : []), ...rules]}>
      <DatePicker className="w-full" format="DD/MM/YYYY" />
    </Form.Item>
  )
}
