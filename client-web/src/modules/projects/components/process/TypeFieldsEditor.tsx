import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Select, Switch, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined } from '@ant-design/icons'
import type { ItemTypeDto, ProjectDetailDto } from '../../models'
import { useSetTypeFields } from '../../hooks/useProjects'
import { fromFormValue, toFormValue, typeFields, type CustomFormValue } from '../../lib/customFields'
import { CustomFieldInput } from '../CustomFieldInput'
import { useProcessActions } from './useProcessActions'

interface Row {
  fieldId: string
  isRequired: boolean
  defaultValue: CustomFormValue
}

/** The custom fields the type's form shows, in order, each required or not and with an optional default. */
export function TypeFieldsEditor({ detail, type }: { detail: ProjectDetailDto; type: ItemTypeDto }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { run } = useProcessActions()
  const save = useSetTypeFields()
  const fields = new Map(detail.fields.map((f) => [f.id, f]))
  const [rows, setRows] = useState<Row[]>(() =>
    typeFields(type, detail.fields).map((tf) => ({
      fieldId: tf.fieldId,
      isRequired: tf.isRequired,
      defaultValue: toFormValue(tf.field.type, tf.defaultValue),
    })),
  )
  const available = detail.fields.filter((f) => !rows.some((r) => r.fieldId === f.id))

  const change = (i: number, patch: Partial<Row>) => setRows((rs) => rs.map((r, j) => (j === i ? { ...r, ...patch } : r)))
  const move = (i: number, delta: number) =>
    setRows((rs) => {
      const next = [...rs]
      ;[next[i], next[i + delta]] = [next[i + delta], next[i]]
      return next
    })

  if (detail.fields.length === 0)
    return <Typography.Text type="secondary">{t('projects.process.noFieldsYet')}</Typography.Text>

  return (
    <div className="flex flex-col gap-3">
      <Typography.Text type="secondary">{t('projects.process.typeFieldsHint')}</Typography.Text>
      {rows.map((row, i) => {
        const field = fields.get(row.fieldId)
        if (!field) return null
        return (
          <div key={row.fieldId} className="flex flex-col gap-2 rounded-lg p-3" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
            <div className="flex items-center gap-2">
              <div className="flex min-w-0 flex-1 flex-col">
                <span className="truncate">{field.name}</span>
                <Typography.Text type="secondary" className="text-xs">{t(`projects.fieldTypes.${field.type}`)}</Typography.Text>
              </div>
              <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} onClick={() => move(i, -1)} aria-label={t('projects.process.moveUp')} />
              <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === rows.length - 1} onClick={() => move(i, 1)} aria-label={t('projects.process.moveDown')} />
              <Button
                type="text"
                size="small"
                icon={<DeleteOutlined />}
                onClick={() => setRows((rs) => rs.filter((_, j) => j !== i))}
                aria-label={t('projects.process.removeField', { name: field.name })}
              />
            </div>
            <div className="grid grid-cols-1 items-center gap-2 sm:grid-cols-[auto_1fr] sm:gap-4">
              <label className="flex items-center gap-2 text-sm">
                <Switch size="small" checked={row.isRequired} onChange={(isRequired) => change(i, { isRequired })} />
                {t('projects.process.required')}
              </label>
              <div className="flex min-w-0 items-center gap-2 text-sm">
                <span className="shrink-0">{t('projects.process.default')}</span>
                <div className="min-w-0 flex-1">
                  <CustomFieldInput field={field} value={row.defaultValue} onChange={(defaultValue) => change(i, { defaultValue })} />
                </div>
              </div>
            </div>
          </div>
        )
      })}
      {available.length > 0 && (
        <Select
          className="w-full sm:w-64"
          placeholder={t('projects.process.addField')}
          value={null}
          onChange={(fieldId: string) => setRows((rs) => [...rs, { fieldId, isRequired: false, defaultValue: undefined }])}
          options={available.map((f) => ({ value: f.id, label: f.name }))}
        />
      )}
      <div className="flex justify-end">
        <Button
          type="primary"
          loading={save.isPending}
          onClick={() =>
            run(
              () =>
                save.mutateAsync({
                  key: detail.project.key,
                  typeId: type.id,
                  body: rows.filter((r) => fields.has(r.fieldId)).map((r) => ({
                    fieldId: r.fieldId,
                    isRequired: r.isRequired,
                    defaultValue: fromFormValue(fields.get(r.fieldId)!.type, r.defaultValue),
                  })),
                }),
              t('projects.process.saved'),
            )
          }
        >
          {t('common.save')}
        </Button>
      </div>
    </div>
  )
}
