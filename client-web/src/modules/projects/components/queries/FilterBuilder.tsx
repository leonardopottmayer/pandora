import { useTranslation } from 'react-i18next'
import { AutoComplete, Button, Checkbox, Input, InputNumber, Select, Space, Typography, theme } from 'antd'
import { CloseOutlined, PlusOutlined } from '@ant-design/icons'
import type { QueryCondition, QueryNode, QueryScalar } from '../../models'
import type { FilterContext } from './filterContext'
import {
  addCondition,
  addGroup,
  asGroup,
  childrenOf,
  fieldKind,
  groupKind,
  isGroup,
  isNot,
  operatorsFor,
  removeChild,
  replaceChild,
  setField,
  setGroupKind,
  setOp,
  toggleNot,
  valueKind,
  type GroupNode,
} from '../../lib/queries'

interface FilterBuilderProps {
  value: GroupNode
  onChange: (group: GroupNode) => void
  ctx: FilterContext
  disabled?: boolean
}

/** The query tree as nested and/or groups of conditions; every edit hands back a new tree. */
export function FilterBuilder({ value, onChange, ctx, disabled }: FilterBuilderProps) {
  return <GroupEditor group={value} onChange={onChange} ctx={ctx} disabled={disabled} />
}

interface EditorProps<T> {
  ctx: FilterContext
  disabled?: boolean
  onChange: (node: T) => void
  onRemove?: () => void
  /** Set when the node sits inside a not. */
  negated?: boolean
  onToggleNot?: () => void
}

function GroupEditor({ group, ctx, disabled, onChange, onRemove, negated, onToggleNot }: EditorProps<GroupNode> & { group: GroupNode }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const children = childrenOf(group)
  return (
    <div
      className="flex flex-col gap-2 rounded-lg p-2"
      style={{ border: `1px solid ${token.colorBorderSecondary}`, background: onRemove ? token.colorFillQuaternary : undefined }}
    >
      <div className="flex flex-wrap items-center gap-2">
        {onToggleNot && <NotToggle checked={!!negated} onChange={onToggleNot} disabled={disabled} />}
        <Select
          size="small"
          className="w-32"
          aria-label={t('projects.queries.all')}
          disabled={disabled}
          value={groupKind(group)}
          onChange={(kind: 'and' | 'or') => onChange(setGroupKind(group, kind))}
          options={[
            { value: 'and', label: t('projects.queries.all') },
            { value: 'or', label: t('projects.queries.any') },
          ]}
        />
        <span className="flex-1" />
        <Button size="small" icon={<PlusOutlined />} disabled={disabled} onClick={() => onChange(addCondition(group))}>
          {t('projects.queries.addCondition')}
        </Button>
        <Button size="small" icon={<PlusOutlined />} disabled={disabled} onClick={() => onChange(addGroup(group))}>
          {t('projects.queries.addGroup')}
        </Button>
        {onRemove && <RemoveButton onClick={onRemove} disabled={disabled} />}
      </div>
      {children.length === 0 && <Typography.Text type="secondary" className="text-xs">{t('projects.queries.emptyGroup')}</Typography.Text>}
      {children.map((child, i) => (
        <NodeEditor
          key={i}
          node={child}
          ctx={ctx}
          disabled={disabled}
          onChange={(next) => onChange(replaceChild(group, i, next))}
          onRemove={() => onChange(removeChild(group, i))}
        />
      ))}
    </div>
  )
}

/** A child of a group: a not is shown as the toggle on the node it wraps. */
function NodeEditor({ node, ...props }: EditorProps<QueryNode> & { node: QueryNode }) {
  const negated = isNot(node)
  const inner = negated ? node.not : node
  const onChange = (next: QueryNode) => props.onChange(negated ? { not: next } : next)
  const common = { ...props, onChange, negated, onToggleNot: () => props.onChange(toggleNot(node)) }
  if (isGroup(inner)) return <GroupEditor group={inner} {...common} />
  if (isNot(inner)) return <NodeEditor node={inner} {...common} />
  return <ConditionEditor condition={inner} {...common} />
}

function ConditionEditor({ condition: c, ctx, disabled, onChange, onRemove, negated, onToggleNot }: EditorProps<QueryNode> & { condition: QueryCondition }) {
  const { t } = useTranslation()
  const ops = operatorsFor(c.field, ctx.fields)
  const kind = valueKind(c.op)
  return (
    <div className="flex flex-col gap-2">
      <div className="flex flex-wrap items-center gap-2">
        {onToggleNot && <NotToggle checked={!!negated} onChange={onToggleNot} disabled={disabled} />}
        <Select
          size="small"
          className="w-full sm:w-44"
          aria-label={t('projects.queries.field')}
          disabled={disabled}
          showSearch={{ optionFilterProp: 'label' }}
          value={c.field}
          onChange={(field: string) => onChange(setField(field, ctx.fields))}
          options={ctx.fieldGroups}
        />
        <Select
          size="small"
          className="w-full sm:w-40"
          aria-label={t('projects.queries.operator')}
          disabled={disabled}
          value={c.op}
          onChange={(op) => onChange(setOp(c, op, ctx.fields))}
          options={ops.map((op) => ({ value: op, label: t(`projects.queries.ops.${op}`) }))}
        />
        {kind !== 'node' && kind !== 'none' && (
          <div className="min-w-0 flex-1">
            <ValueInput condition={c} ctx={ctx} disabled={disabled} onChange={(value) => onChange({ ...c, value })} />
          </div>
        )}
        {(kind === 'node' || kind === 'none') && <span className="flex-1" />}
        {onRemove && <RemoveButton onClick={onRemove} disabled={disabled} />}
      </div>
      {kind === 'node' && (
        <div className="pl-4">
          <GroupEditor
            group={asGroup(c.value as QueryNode | null)}
            ctx={ctx}
            disabled={disabled}
            onChange={(value) => onChange({ ...c, value })}
          />
        </div>
      )}
    </div>
  )
}

const DATE_MACROS = ['@today', '@today-7', '@today+7', '@today-30']

function ValueInput({ condition: c, ctx, disabled, onChange }: { condition: QueryCondition; ctx: FilterContext; disabled?: boolean; onChange: (v: QueryCondition['value']) => void }) {
  const { t } = useTranslation()
  const fk = fieldKind(c.field, ctx.fields)
  const options = ctx.valuesOf(c.field)
  const label = t('projects.queries.value')
  const common = { size: 'small' as const, disabled, 'aria-label': label, className: 'w-full' }
  const num = (v: QueryScalar) => (fk === 'number' && v !== null && v !== '' && !Number.isNaN(Number(v)) ? Number(v) : v)

  switch (valueKind(c.op)) {
    case 'list':
      return (
        <Select
          {...common}
          mode="tags"
          tokenSeparators={[',']}
          value={(Array.isArray(c.value) ? c.value : []).map(String)}
          onChange={(v: string[]) => onChange(v.map(num))}
          options={options}
        />
      )
    case 'range': {
      const [from, to] = Array.isArray(c.value) ? c.value : [null, null]
      const set = (i: number, v: QueryScalar) => onChange(i === 0 ? [v, to] : [from, v])
      const one = (i: number, v: QueryScalar, name: string) =>
        fk === 'number' ? (
          <InputNumber size="small" disabled={disabled} aria-label={name} className="w-full" value={v as number | null} onChange={(n) => set(i, n)} />
        ) : (
          <DateText disabled={disabled} label={name} value={v} onChange={(s) => set(i, s)} />
        )
      return (
        <Space.Compact className="w-full">
          {one(0, from, t('projects.queries.from'))}
          {one(1, to, t('projects.queries.to'))}
        </Space.Compact>
      )
    }
    case 'date':
      return <DateText disabled={disabled} label={label} value={c.value as QueryScalar} onChange={onChange} />
    default:
      if (fk === 'boolean')
        return <Select {...common} value={String(c.value ?? true)} onChange={(v: string) => onChange(v === 'true')} options={options} />
      if (fk === 'number')
        return <InputNumber {...common} value={(c.value as number | null) ?? null} onChange={(n) => onChange(n)} />
      if (fk === 'date') return <DateText disabled={disabled} label={label} value={c.value as QueryScalar} onChange={onChange} />
      if (options.length)
        return (
          <Select
            {...common}
            showSearch={{ optionFilterProp: 'label' }}
            value={(c.value as string) || undefined}
            onChange={(v: string) => onChange(v)}
            options={options}
          />
        )
      return <Input {...common} value={(c.value as string) ?? ''} onChange={(e) => onChange(e.target.value)} />
  }
}

/** A date as text, so the macros (`@today-7`) fit: the backend reads both. */
function DateText({ value, onChange, label, disabled }: { value: QueryScalar | undefined; onChange: (v: string) => void; label: string; disabled?: boolean }) {
  const { t } = useTranslation()
  return (
    <AutoComplete
      size="small"
      disabled={disabled}
      aria-label={label}
      className="w-full"
      placeholder={t('projects.queries.datePlaceholder')}
      value={value == null ? '' : String(value)}
      onChange={(v: string) => onChange(v)}
      options={DATE_MACROS.map((m) => ({ value: m, label: m === '@today' ? t('projects.queries.macros.today') : m }))}
    />
  )
}

function NotToggle({ checked, onChange, disabled }: { checked: boolean; onChange: () => void; disabled?: boolean }) {
  const { t } = useTranslation()
  return (
    <Checkbox checked={checked} onChange={onChange} disabled={disabled}>
      {t('projects.queries.not')}
    </Checkbox>
  )
}

function RemoveButton({ onClick, disabled }: { onClick: () => void; disabled?: boolean }) {
  const { t } = useTranslation()
  return <Button size="small" type="text" icon={<CloseOutlined />} disabled={disabled} aria-label={t('projects.queries.removeNode')} onClick={onClick} />
}
