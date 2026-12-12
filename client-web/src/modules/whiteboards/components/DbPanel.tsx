import { useTranslation } from 'react-i18next'
import { AutoComplete, Button, Checkbox, Input, Select, Tooltip, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, CloseOutlined, DeleteOutlined, MoreOutlined, PlusOutlined } from '@ant-design/icons'
import { useState } from 'react'
import type { Engine } from '../engine/Engine'
import { newId, type BoardItem, type ItemData } from '../engine/model'
import { addColumn, columnsOf, referenceOf, referenceShape, withColumns, type DbColumn, type DbReference } from '../engine/items/dbtable'
import { DIALECTS, DIALECT_TYPES, dialectOf } from '../lib/dialects'

interface Props {
  engine: Engine
  /** The table or the reference (a connector) selected. */
  item: BoardItem
  onClose: () => void
}

interface Named {
  id: string
  name?: string
  columns?: string[]
  expression?: string
  unique?: boolean
}

const ACTIONS = ['no-action', 'restrict', 'cascade', 'set-null', 'set-default']

/** A text input that commits when left or on Enter, so a word typed is one undo step, not one per key. */
export function Field({ value, placeholder, onCommit, mono }: { value?: string; placeholder?: string; onCommit: (value: string) => void; mono?: boolean }) {
  const commit = (text: string) => text.trim() !== (value ?? '') && onCommit(text.trim())
  return (
    <Input
      key={value ?? ''}
      size="small"
      defaultValue={value}
      placeholder={placeholder}
      aria-label={placeholder}
      className={mono ? 'font-mono' : undefined}
      onBlur={(e) => commit(e.target.value)}
      onPressEnter={(e) => commit(e.currentTarget.value)}
      onKeyDown={(e) => e.stopPropagation()}
    />
  )
}

/** The side panel of a database table (its columns, keys, checks, indexes and the board's dialect) or of a reference. */
export function DbPanel({ engine, item, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const reference = referenceOf(item)
  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-96 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.db.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t(reference ? 'whiteboards.db.reference' : 'whiteboards.db.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        {reference ? <ReferenceForm engine={engine} item={item} reference={reference} /> : <TableForm engine={engine} item={item} />}
      </div>
    </div>
  )
}

export function Section({ title, onAdd, children }: { title: string; onAdd?: () => void; children: React.ReactNode }) {
  const { t } = useTranslation()
  return (
    <section className="mb-4 flex flex-col gap-2">
      <div className="flex items-center justify-between">
        <Typography.Text type="secondary" className="text-xs uppercase tracking-wide">{title}</Typography.Text>
        {onAdd && <Button type="text" size="small" icon={<PlusOutlined />} aria-label={t('whiteboards.db.add')} onClick={onAdd} />}
      </div>
      {children}
    </section>
  )
}

function TableForm({ engine, item }: { engine: Engine; item: BoardItem }) {
  const { t } = useTranslation()
  const [open, setOpen] = useState<string | null>(null)
  const columns = columnsOf(item)
  const dialect = dialectOf(engine.setting('dialect'))
  const types = DIALECT_TYPES[dialect].map((value) => ({ value }))
  const set = (data: ItemData) => engine.setData(item.id, data)
  const text = (key: string) => (typeof item.data[key] === 'string' ? (item.data[key] as string) : undefined)
  const change = (id: string, patch: Partial<DbColumn>) =>
    set(withColumns(item, columns.map((c) => (c.id === id ? clean({ ...c, ...patch }) : c))))
  const move = (index: number, by: number) => {
    const next = [...columns]
    ;[next[index], next[index + by]] = [next[index + by], next[index]]
    set(withColumns(item, next))
  }
  // Removing a column also takes it out of the table's keys and indexes.
  const remove = (id: string) =>
    set({
      ...withColumns(item, columns.filter((c) => c.id !== id)),
      ...(['uniques', 'indexes'] as const).reduce<ItemData>((data, key) => {
        const list = listOf(item, key)
        return list.length ? { ...data, [key]: list.map((u) => ({ ...u, columns: u.columns?.filter((c) => c !== id) })).filter((u) => u.columns?.length) } : data
      }, {}),
    })
  const names = (value: string) => value.trim()
  const taken = (id: string, name: string) => columns.some((c) => c.id !== id && c.name.toLowerCase() === name.toLowerCase())

  return (
    <>
      <Section title={t('whiteboards.db.table')}>
        <Field value={text('name')} placeholder={t('whiteboards.db.name')} onCommit={(v) => v && set({ ...item.data, name: v.slice(0, 100) })} />
        <Field value={text('schema')} placeholder={t('whiteboards.db.schema')} onCommit={(v) => set({ ...item.data, schema: v.slice(0, 100) || undefined })} />
        <Field value={text('comment')} placeholder={t('whiteboards.db.comment')} onCommit={(v) => set({ ...item.data, comment: v.slice(0, 1000) || undefined })} />
        <div className="flex items-center gap-2">
          <Typography.Text type="secondary" className="text-xs">{t('whiteboards.db.dialect')}</Typography.Text>
          <Select size="small" className="flex-1" value={dialect} onChange={(v) => engine.setSetting('dialect', v)} options={DIALECTS.map((d) => ({ value: d, label: t(`whiteboards.db.dialects.${d}`) }))} />
        </div>
      </Section>

      <Section title={t('whiteboards.db.columns')} onAdd={() => set(addColumn(item)?.data ?? item.data)}>
        {columns.map((column, i) => (
          <div key={column.id} className="flex flex-col gap-1 rounded border border-solid border-black/10 p-2 dark:border-white/10">
            <div className="flex items-center gap-1">
              <Field value={column.name} placeholder={t('whiteboards.db.name')} onCommit={(v) => names(v) && !taken(column.id, v) && change(column.id, { name: v.slice(0, 100) })} />
              <AutoComplete
                key={column.type ?? ''}
                size="small"
                className="w-40 shrink-0"
                defaultValue={column.type}
                options={types}
                placeholder={t('whiteboards.db.type')}
                aria-label={t('whiteboards.db.type')}
                filterOption={(input, option) => String(option?.value).toLowerCase().includes(input.toLowerCase())}
                onBlur={(e) => change(column.id, { type: (e.target as HTMLInputElement).value.trim().slice(0, 100) || undefined })}
                onSelect={(v: string) => change(column.id, { type: v })}
                onKeyDown={(e) => e.stopPropagation()}
              />
            </div>
            <div className="flex items-center gap-1">
              {(['pk', 'nn', 'uk', 'identity'] as const).map((flag) => (
                <Checkbox key={flag} checked={!!column[flag]} onChange={(e) => change(column.id, { [flag]: e.target.checked || undefined })}>
                  <span className="text-xs">{t(`whiteboards.db.flags.${flag}`)}</span>
                </Checkbox>
              ))}
              <span className="flex-1" />
              <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} aria-label={t('whiteboards.db.up')} onClick={() => move(i, -1)} />
              <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === columns.length - 1} aria-label={t('whiteboards.db.down')} onClick={() => move(i, 1)} />
              <Tooltip title={t('whiteboards.db.more')}>
                <Button type={open === column.id ? 'primary' : 'text'} size="small" icon={<MoreOutlined />} aria-label={t('whiteboards.db.more')} aria-expanded={open === column.id} onClick={() => setOpen(open === column.id ? null : column.id)} />
              </Tooltip>
              <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={t('whiteboards.db.remove')} onClick={() => remove(column.id)} />
            </div>
            {open === column.id && (
              <>
                <Field value={column.default} placeholder={t('whiteboards.db.default')} mono onCommit={(v) => change(column.id, { default: v.slice(0, 1000) || undefined })} />
                <Field value={column.check} placeholder={t('whiteboards.db.check')} mono onCommit={(v) => change(column.id, { check: v.slice(0, 1000) || undefined })} />
                <Field value={column.comment} placeholder={t('whiteboards.db.comment')} onCommit={(v) => change(column.id, { comment: v.slice(0, 1000) || undefined })} />
              </>
            )}
          </div>
        ))}
      </Section>

      <NamedList engine={engine} item={item} field="uniques" columns={columns} />
      <NamedList engine={engine} item={item} field="indexes" columns={columns} />
      <NamedList engine={engine} item={item} field="checks" columns={columns} />
    </>
  )
}

const listOf = (item: BoardItem, key: string): Named[] => (Array.isArray(item.data[key]) ? (item.data[key] as Named[]) : [])

/** Drops a column's empty or false fields, as the document keeps them. */
const clean = <T extends object>(value: T): T =>
  Object.fromEntries(Object.entries(value).filter(([, v]) => v !== undefined && v !== false && v !== '')) as T

/** The table's unique keys, indexes or checks: each named, over its columns (or an expression, for a check). */
function NamedList({ engine, item, field, columns }: { engine: Engine; item: BoardItem; field: 'uniques' | 'indexes' | 'checks'; columns: DbColumn[] }) {
  const { t } = useTranslation()
  const list = listOf(item, field)
  const set = (next: Named[]) => engine.setData(item.id, { ...item.data, [field]: next.length ? next : undefined })
  const change = (id: string, patch: Partial<Named>) => set(list.map((n) => (n.id === id ? clean({ ...n, ...patch }) : n)))
  const add = () => {
    if (field === 'checks') return set([...list, { id: newId(), expression: 'true' }])
    if (columns.length) set([...list, { id: newId(), columns: [columns[0].id] }])
  }
  return (
    <Section title={t(`whiteboards.db.${field}`)} onAdd={add}>
      {list.map((entry) => (
        <div key={entry.id} className="flex flex-col gap-1">
          <div className="flex items-center gap-1">
            <Field value={entry.name} placeholder={t('whiteboards.db.constraintName')} onCommit={(v) => change(entry.id, { name: v.slice(0, 100) || undefined })} />
            {field === 'indexes' && (
              <Checkbox checked={!!entry.unique} onChange={(e) => change(entry.id, { unique: e.target.checked || undefined })}>
                <span className="text-xs">{t('whiteboards.db.flags.uk')}</span>
              </Checkbox>
            )}
            <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={t('whiteboards.db.remove')} onClick={() => set(list.filter((n) => n.id !== entry.id))} />
          </div>
          {field === 'checks' ? (
            <Field value={entry.expression} placeholder={t('whiteboards.db.expression')} mono onCommit={(v) => v && change(entry.id, { expression: v.slice(0, 1000) })} />
          ) : (
            // The columns in the order picked: an index's order matters.
            <Select
              size="small"
              mode="multiple"
              value={entry.columns ?? []}
              aria-label={t('whiteboards.db.columns')}
              options={columns.map((c) => ({ value: c.id, label: c.name }))}
              onChange={(v: string[]) => v.length && change(entry.id, { columns: v })}
            />
          )}
        </div>
      ))}
    </Section>
  )
}

/** A reference: its name, the child → parent column pairs, the actions, and the ends its columns make (read-only). */
function ReferenceForm({ engine, item, reference }: { engine: Engine; item: BoardItem; reference: DbReference }) {
  const { t } = useTranslation()
  const child = engine.item(String((item.data.from as { item?: string } | undefined)?.item))
  const parent = engine.item(String((item.data.to as { item?: string } | undefined)?.item))
  if (!child || !parent) return null
  const set = (patch: Partial<DbReference>) => engine.setData(item.id, { ...item.data, reference: clean({ ...reference, ...patch }) })
  const pairs = reference.columns
  const options = (table: BoardItem) => columnsOf(table).map((c) => ({ value: c.id, label: c.name }))
  const shape = referenceShape(reference, child)
  const firstFree = (table: BoardItem) => columnsOf(table)[0]?.id

  return (
    <>
      <Section title={t('whiteboards.db.reference')}>
        <Typography.Text>{`${String(child.data.name)} → ${String(parent.data.name)}`}</Typography.Text>
        <Field value={reference.name} placeholder={t('whiteboards.db.constraintName')} onCommit={(v) => set({ name: v.slice(0, 100) || undefined })} />
      </Section>
      <Section
        title={t('whiteboards.db.pairs')}
        onAdd={() => firstFree(child) && firstFree(parent) && set({ columns: [...pairs, { from: firstFree(child)!, to: firstFree(parent)! }] })}
      >
        {pairs.map((pair, i) => (
          <div key={i} className="flex items-center gap-1">
            <Select size="small" className="flex-1" value={pair.from} options={options(child)} aria-label={t('whiteboards.db.childColumn')} onChange={(from) => set({ columns: pairs.map((p, j) => (j === i ? { ...p, from } : p)) })} />
            <span>→</span>
            <Select size="small" className="flex-1" value={pair.to} options={options(parent)} aria-label={t('whiteboards.db.parentColumn')} onChange={(to) => set({ columns: pairs.map((p, j) => (j === i ? { ...p, to } : p)) })} />
            <Button type="text" size="small" danger icon={<DeleteOutlined />} disabled={pairs.length === 1} aria-label={t('whiteboards.db.remove')} onClick={() => set({ columns: pairs.filter((_, j) => j !== i) })} />
          </div>
        ))}
      </Section>
      <Section title={t('whiteboards.db.actions')}>
        {(['onDelete', 'onUpdate'] as const).map((key) => (
          <div key={key} className="flex items-center gap-2">
            <Typography.Text type="secondary" className="w-24 text-xs">{t(`whiteboards.db.${key}`)}</Typography.Text>
            <Select size="small" className="flex-1" value={reference[key] ?? 'no-action'} options={ACTIONS.map((a) => ({ value: a, label: t(`whiteboards.db.action.${a}`) }))} onChange={(v) => set({ [key]: v === 'no-action' ? undefined : v })} />
          </div>
        ))}
      </Section>
      <Section title={t('whiteboards.db.cardinality')}>
        <Typography.Text type="secondary" className="text-xs">
          {t(`whiteboards.db.ends.${shape.parentEnd}`)} → {t(`whiteboards.db.ends.child-${shape.childEnd}`)} · {t(shape.identifying ? 'whiteboards.db.identifying' : 'whiteboards.db.nonIdentifying')}
        </Typography.Text>
      </Section>
    </>
  )
}
