import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Checkbox, Dropdown, Input, InputNumber, Select, Typography, theme } from 'antd'
import { CloseOutlined, DeleteOutlined, DownOutlined, PlusOutlined, RightOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import type { BoardItem, ItemData } from '../engine/model'
import { readNumber } from '../engine/items/chart'
import {
  addField,
  addRecord,
  FIELD_TYPES,
  fieldsOf,
  kanbanGroup,
  matrixFields,
  newOption,
  pastedRecords,
  RECORDS_VIEWS,
  recordsOf,
  removeField,
  removeRecord,
  TIMELINE_SCALES,
  timelineFields,
  viewOf,
  withField,
  withSetting,
  withValue,
  type RecordField,
  type RecordRow,
} from '../engine/items/records'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  item: BoardItem
  isDark: boolean
  onClose: () => void
}

/** The side panel of a records item: its view and the view's settings, its fields, its records, and paste. */
export function RecordsPanel({ engine, item, isDark, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [open, setOpen] = useState<string | null>(null)
  const view = viewOf(item)
  const fields = fieldsOf(item)
  const records = recordsOf(item)
  const apply = (data: ItemData | null) => data && engine.setData(item.id, data)
  const of = (type: RecordField['type']) => fields.filter((f) => f.type === type).map((f) => ({ value: f.id, label: f.name }))
  const setting = (v: 'kanban' | 'timeline' | 'matrix', key: string, label: string, value: unknown, options: { value: string; label: string }[], clear = false) => (
    <label className="flex items-center justify-between gap-2 text-xs">
      <span>{label}</span>
      <Select
        size="small"
        className="w-44"
        value={value as string | undefined}
        allowClear={clear}
        aria-label={label}
        onChange={(next) => apply(withSetting(item, v, key, next ?? undefined))}
        options={options}
      />
    </label>
  )
  const timeline = timelineFields(item)
  const matrix = matrixFields(item)

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-96 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.records.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.records.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.records.view')}>
          <Field value={typeof item.data.title === 'string' ? item.data.title : ''} placeholder={t('whiteboards.records.name')} onCommit={(v) => apply({ ...item.data, title: v.slice(0, 200) })} />
          <Select
            size="small"
            value={view}
            aria-label={t('whiteboards.style.view')}
            onChange={(v) => apply({ ...item.data, view: v })}
            options={RECORDS_VIEWS.map((v) => ({ value: v, label: t(`whiteboards.style.recordsViews.${v}`) }))}
          />
          {view === 'kanban' && setting('kanban', 'group', t('whiteboards.records.groupBy'), kanbanGroup(item)?.id, of('select'))}
          {view === 'timeline' && (
            <>
              {setting('timeline', 'start', t('whiteboards.records.start'), timeline.start?.id, of('date'))}
              {setting('timeline', 'end', t('whiteboards.records.end'), timeline.end?.id, of('date'), true)}
              {setting('timeline', 'group', t('whiteboards.records.groupBy'), timeline.group?.id, of('select'), true)}
              {setting('timeline', 'scale', t('whiteboards.records.scale'), timeline.scale, TIMELINE_SCALES.map((s) => ({ value: s, label: t(`whiteboards.records.scales.${s}`) })))}
            </>
          )}
          {view === 'matrix' && (
            <>
              {setting('matrix', 'x', t('whiteboards.records.xAxis'), matrix.x?.id, of('number'))}
              {setting('matrix', 'y', t('whiteboards.records.yAxis'), matrix.y?.id, of('number'))}
              <label className="flex items-center justify-between gap-2 text-xs">
                <span>{t('whiteboards.records.max')}</span>
                <InputNumber
                  size="small"
                  className="w-44"
                  min={0.001}
                  max={1_000_000}
                  value={matrix.max}
                  aria-label={t('whiteboards.records.max')}
                  onKeyDown={(e) => e.stopPropagation()}
                  onChange={(v) => typeof v === 'number' && v > 0 && apply(withSetting(item, 'matrix', 'max', v))}
                />
              </label>
              <div className="grid grid-cols-2 gap-1">
                {matrix.labels.map((text, i) => (
                  <Field
                    key={i}
                    value={text}
                    placeholder={t(`whiteboards.records.quadrants.${i}`)}
                    onCommit={(v) => apply(withSetting(item, 'matrix', 'labels', matrix.labels.map((l, j) => (j === i ? v.slice(0, 100) : l))))}
                  />
                ))}
              </div>
            </>
          )}
          {(view === 'kanban' || view === 'timeline' || view === 'matrix') && (
            <Typography.Text type="secondary" className="text-xs">{t(`whiteboards.records.drag.${view}`)}</Typography.Text>
          )}
        </Section>

        <Section title={t('whiteboards.records.fields')} onAdd={addField(item) ? () => apply(addField(item)) : undefined}>
          {fields.map((field, i) => (
            <FieldEditor key={field.id} field={field} first={i === 0} isDark={isDark} onChange={(patch) => apply(withField(item, field.id, patch))} onRemove={() => apply(removeField(item, field.id))} />
          ))}
        </Section>

        <Section title={t('whiteboards.records.records', { count: records.length })} onAdd={addRecord(item) ? () => apply(addRecord(item)) : undefined}>
          {records.map((record) => (
            <RecordEditor
              key={record.id}
              record={record}
              fields={fields}
              open={open === record.id}
              onToggle={() => setOpen(open === record.id ? null : record.id)}
              onValue={(fieldId, value) => apply(withValue(item, record.id, fieldId, value))}
              onRemove={() => apply(removeRecord(item, record.id))}
            />
          ))}
          <Input.TextArea
            rows={2}
            value=""
            placeholder={t('whiteboards.records.paste')}
            aria-label={t('whiteboards.records.paste')}
            onKeyDown={(e) => e.stopPropagation()}
            onPaste={(e) => {
              e.preventDefault()
              apply(pastedRecords(item, e.clipboardData.getData('text'), readNumber))
            }}
          />
        </Section>
      </div>
    </div>
  )
}

function FieldEditor({ field, first, isDark, onChange, onRemove }: { field: RecordField; first: boolean; isDark: boolean; onChange: (patch: Partial<RecordField>) => void; onRemove: () => void }) {
  const { t } = useTranslation()
  const options = field.options ?? []
  return (
    <div className="flex flex-col gap-1 rounded border border-solid border-black/10 p-2 dark:border-white/10">
      <div className="flex items-center gap-1">
        <div className="flex-1">
          <Field value={field.name} placeholder={t('whiteboards.records.fieldName')} onCommit={(v) => v && onChange({ name: v.slice(0, 100) })} />
        </div>
        <Select
          size="small"
          className="w-28"
          value={field.type}
          disabled={first}
          aria-label={t('whiteboards.records.fieldType')}
          onChange={(type) => onChange({ type })}
          options={FIELD_TYPES.map((type) => ({ value: type, label: t(`whiteboards.records.types.${type}`) }))}
        />
        <Button type="text" size="small" icon={<DeleteOutlined />} disabled={first} aria-label={t('whiteboards.records.remove')} onClick={onRemove} />
      </div>
      {(field.type === 'select' || field.type === 'tags') && (
        <div className="flex flex-col gap-1 pl-2">
          {options.map((option) => (
            <div key={option.id} className="flex items-center gap-1">
              <Dropdown
                trigger={['click']}
                menu={{
                  items: PALETTE_NAMES.map((name) => ({
                    key: name,
                    label: <span className="inline-block h-3 w-3 rounded-full" style={{ background: boardColor(name, isDark) }} />,
                  })),
                  onClick: ({ key }) => onChange({ options: options.map((o) => (o.id === option.id ? { ...o, color: key } : o)) }),
                }}
              >
                <button type="button" className="h-4 w-4 shrink-0 cursor-pointer rounded-full border-0" style={{ background: boardColor(option.color ?? 'gray', isDark) }} aria-label={t('whiteboards.records.color')} />
              </Dropdown>
              <div className="flex-1">
                <Field value={option.name} placeholder={t('whiteboards.records.option')} onCommit={(v) => v && onChange({ options: options.map((o) => (o.id === option.id ? { ...o, name: v.slice(0, 100) } : o)) })} />
              </div>
              <Button
                type="text"
                size="small"
                icon={<DeleteOutlined />}
                disabled={options.length <= 1}
                aria-label={t('whiteboards.records.remove')}
                onClick={() => onChange({ options: options.filter((o) => o.id !== option.id) })}
              />
            </div>
          ))}
          <Button size="small" type="dashed" icon={<PlusOutlined />} disabled={!newOption(field)} onClick={() => onChange({ options: [...options, newOption(field)!] })}>
            {t('whiteboards.records.addOption')}
          </Button>
        </div>
      )}
    </div>
  )
}

function RecordEditor({ record, fields, open, onToggle, onValue, onRemove }: {
  record: RecordRow
  fields: RecordField[]
  open: boolean
  onToggle: () => void
  onValue: (fieldId: string, value: unknown) => void
  onRemove: () => void
}) {
  const { t } = useTranslation()
  const [name, ...rest] = fields
  return (
    <div className="flex flex-col gap-1">
      <div className="flex items-center gap-1">
        <Button type="text" size="small" icon={open ? <DownOutlined /> : <RightOutlined />} aria-label={t('whiteboards.records.details')} aria-expanded={open} onClick={onToggle} />
        <div className="flex-1">
          <Field value={typeof record.values[name.id] === 'string' ? (record.values[name.id] as string) : ''} placeholder={name.name} onCommit={(v) => onValue(name.id, v.slice(0, 1000))} />
        </div>
        <Button type="text" size="small" icon={<DeleteOutlined />} aria-label={t('whiteboards.records.remove')} onClick={onRemove} />
      </div>
      {open && (
        <div className="flex flex-col gap-1 pb-2 pl-8">
          {rest.map((field) => (
            <label key={field.id} className="flex items-center justify-between gap-2 text-xs">
              <span className="truncate">{field.name}</span>
              <div className="w-44 shrink-0">
                <ValueEditor field={field} value={record.values[field.id]} onChange={(v) => onValue(field.id, v)} />
              </div>
            </label>
          ))}
        </div>
      )}
    </div>
  )
}

function ValueEditor({ field, value, onChange }: { field: RecordField; value: unknown; onChange: (value: unknown) => void }) {
  const stop = (e: React.KeyboardEvent) => e.stopPropagation()
  const options = (field.options ?? []).map((o) => ({ value: o.id, label: o.name }))
  switch (field.type) {
    case 'text':
      return <Field value={typeof value === 'string' ? value : ''} placeholder={field.name} onCommit={(v) => onChange(v.slice(0, 1000))} />
    case 'number':
      return <InputNumber size="small" className="w-full" value={typeof value === 'number' ? value : null} aria-label={field.name} onKeyDown={stop} onChange={(v) => onChange(v ?? undefined)} />
    case 'date':
      return <Input size="small" type="date" value={typeof value === 'string' ? value : ''} aria-label={field.name} onKeyDown={stop} onChange={(e) => onChange(e.target.value || undefined)} />
    case 'checkbox':
      return <Checkbox checked={value === true} aria-label={field.name} onChange={(e) => onChange(e.target.checked)} />
    case 'select':
      return <Select size="small" className="w-full" allowClear value={value as string | undefined} aria-label={field.name} options={options} onChange={(v) => onChange(v)} />
    case 'tags':
      return <Select size="small" className="w-full" mode="multiple" value={Array.isArray(value) ? (value as string[]) : []} aria-label={field.name} options={options} onChange={(v) => onChange(v)} />
  }
}
