import dayjs, { type Dayjs } from 'dayjs'
import type { TFunction } from 'i18next'
import type { CustomFieldDto, CustomValue, FieldType, ItemTypeDto, ItemTypeFieldDto } from '../models'

/** What an antd input holds for a field: dates as Dayjs, the rest as their JSON value. */
export type CustomFormValue = CustomValue | Dayjs | null | undefined

export type TypeField = ItemTypeFieldDto & { field: CustomFieldDto }

/** The type's custom fields with their definitions, in form order; fields that no longer exist drop out. */
export function typeFields(type: ItemTypeDto | undefined, fields: CustomFieldDto[]): TypeField[] {
  const byId = new Map(fields.map((f) => [f.id, f]))
  return [...(type?.fields ?? [])]
    .sort((a, b) => a.position - b.position)
    .flatMap((tf) => {
      const field = byId.get(tf.fieldId)
      return field ? [{ ...tf, field }] : []
    })
}

/** A stored value as the field's input takes it. */
export function toFormValue(type: FieldType, value: CustomValue | null | undefined): CustomFormValue {
  if (value == null) return undefined
  return type === 'date' || type === 'date-time' ? dayjs(value as string) : value
}

/** An input's value as the API takes it; empty means null (no value). */
export function fromFormValue(type: FieldType, value: CustomFormValue): CustomValue | null {
  if (value == null || value === '') return null
  if (dayjs.isDayjs(value)) return type === 'date' ? value.format('YYYY-MM-DD') : value.format()
  if (typeof value === 'string') return value.trim() || null
  if (Array.isArray(value)) return value.length ? value : null
  return value
}

/** Only the keys whose value changed, null for the ones cleared: an update changes just those. */
export function changedCustom(
  original: Record<string, CustomValue>,
  next: Record<string, CustomValue | null>,
): Record<string, CustomValue | null> {
  const changed: Record<string, CustomValue | null> = {}
  for (const [id, value] of Object.entries(next))
    if (JSON.stringify(original[id] ?? null) !== JSON.stringify(value)) changed[id] = value
  return changed
}

/** The history's name for a changed field; custom values come as `custom:{fieldId}`. */
export function historyLabel(field: string, fields: CustomFieldDto[], t: TFunction): string {
  if (field.startsWith('custom:')) {
    const id = field.slice('custom:'.length)
    return fields.find((f) => f.id === id)?.name ?? t('projects.history.removedField')
  }
  // A move between board columns sharing a state comes as `board:{boardId}`.
  if (field.startsWith('board:')) return t('projects.history.boardColumn')
  return t(`projects.fields.${field}`, { defaultValue: field })
}
