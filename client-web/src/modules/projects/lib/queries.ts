import type {
  CustomFieldDto,
  QueryColumnDto,
  QueryCondition,
  QueryDto,
  QueryGroupDto,
  QueryNode,
  QueryOp,
  QueryResultDto,
  QueryRowDto,
} from '../models'
import { LINK_RELATION_KINDS } from '../models'

/** How a field is filtered: it decides the operators and the value input. */
export type FieldKind = 'text' | 'number' | 'date' | 'choice' | 'path' | 'user' | 'tags' | 'boolean' | 'parent' | 'relation'

/** The system fields a condition can use, in the picker's order. */
export const SYSTEM_FIELDS: [string, FieldKind][] = [
  ['key', 'text'],
  ['title', 'text'],
  ['type', 'choice'],
  ['state', 'choice'],
  ['category', 'choice'],
  ['reason', 'text'],
  ['assignee', 'user'],
  ['priority', 'number'],
  ['tags', 'tags'],
  ['iteration', 'path'],
  ['area', 'path'],
  ['release', 'choice'],
  ['storyPoints', 'number'],
  ['originalWork', 'number'],
  ['remainingWork', 'number'],
  ['completedWork', 'number'],
  ['startDate', 'date'],
  ['dueDate', 'date'],
  ['targetDate', 'date'],
  ['createdAt', 'date'],
  ['changedAt', 'date'],
  ['closedAt', 'date'],
  ['parent', 'parent'],
  ['hasChildren', 'boolean'],
  ['children', 'relation'],
]

/** Relation fields: `linked:blocks`, `linked:blocked-by`… */
export const LINK_FIELDS = LINK_RELATION_KINDS.map((k) => `linked:${k}`)

const systemKinds = new Map(SYSTEM_FIELDS)

const customKinds: Record<CustomFieldDto['type'], FieldKind> = {
  text: 'text',
  'long-text': 'text',
  url: 'text',
  number: 'number',
  decimal: 'number',
  date: 'date',
  'date-time': 'date',
  boolean: 'boolean',
  'single-select': 'choice',
  'multi-select': 'tags',
  user: 'user',
}

export const customFieldOf = (field: string, fields: CustomFieldDto[]) =>
  field.startsWith('custom:') ? fields.find((f) => f.id === field.slice('custom:'.length)) : undefined

export function fieldKind(field: string, fields: CustomFieldDto[]): FieldKind {
  if (field.startsWith('linked:')) return 'relation'
  const custom = customFieldOf(field, fields)
  if (custom) return customKinds[custom.type]
  return systemKinds.get(field) ?? 'text'
}

const OPS: Record<FieldKind, QueryOp[]> = {
  text: ['contains', 'eq', 'neq', 'not-contains', 'starts-with', 'in', 'not-in', 'empty', 'not-empty'],
  number: ['eq', 'neq', 'lt', 'lte', 'gt', 'gte', 'between', 'in', 'not-in', 'empty', 'not-empty'],
  date: ['eq', 'neq', 'lt', 'lte', 'gt', 'gte', 'between', 'empty', 'not-empty'],
  choice: ['eq', 'neq', 'in', 'not-in', 'empty', 'not-empty'],
  path: ['eq', 'neq', 'under', 'in', 'not-in', 'empty', 'not-empty'],
  user: ['eq', 'neq', 'in', 'not-in', 'empty', 'not-empty'],
  tags: ['contains', 'not-contains', 'eq', 'neq', 'empty', 'not-empty'],
  boolean: ['eq'],
  parent: ['eq', 'neq', 'empty', 'not-empty', 'match'],
  relation: ['match'],
}

/** The fields the history can answer about. */
const HISTORY_OPS: Record<string, QueryOp[]> = {
  state: ['was-ever', 'changed-since'],
  category: ['was-ever'],
  assignee: ['was-ever', 'changed-since'],
  iteration: ['was-ever', 'changed-since'],
}

/** The operators a field takes, the most used first. */
export function operatorsFor(field: string, fields: CustomFieldDto[]): QueryOp[] {
  return [...OPS[fieldKind(field, fields)], ...(HISTORY_OPS[field] ?? [])]
}

/** What the value of a condition is: none, one, a list, a [from, to] pair, a date or a nested node. */
export type ValueKind = 'none' | 'single' | 'list' | 'range' | 'date' | 'node'

export function valueKind(op: QueryOp): ValueKind {
  switch (op) {
    case 'empty':
    case 'not-empty':
      return 'none'
    case 'in':
    case 'not-in':
      return 'list'
    case 'between':
      return 'range'
    case 'changed-since':
      return 'date'
    case 'match':
      return 'node'
    default:
      return 'single'
  }
}

function defaultValue(op: QueryOp, kind: FieldKind): QueryCondition['value'] {
  switch (valueKind(op)) {
    case 'none':
      return undefined
    case 'list':
      return []
    case 'range':
      return [null, null]
    case 'node':
      return { and: [] }
    case 'date':
      return '@today-7'
    default:
      return kind === 'boolean' ? true : kind === 'number' ? null : ''
  }
}

const condition = (field: string, op: QueryOp, value: QueryCondition['value']): QueryCondition =>
  value === undefined ? { field, op } : { field, op, value }

// The tree, edited immutably: the builder replaces a node with the result.

export type GroupNode = { and: QueryNode[] } | { or: QueryNode[] }

export const isGroup = (n: QueryNode): n is GroupNode => 'and' in n || 'or' in n
export const isNot = (n: QueryNode): n is { not: QueryNode } => 'not' in n
export const groupKind = (g: GroupNode): 'and' | 'or' => ('and' in g ? 'and' : 'or')
export const childrenOf = (g: GroupNode): QueryNode[] => ('and' in g ? g.and : g.or)

const withChildren = (g: GroupNode, children: QueryNode[]): GroupNode => (groupKind(g) === 'and' ? { and: children } : { or: children })

export const newCondition = (): QueryCondition => ({ field: 'title', op: 'contains', value: '' })

export const addCondition = (g: GroupNode): GroupNode => withChildren(g, [...childrenOf(g), newCondition()])
export const addGroup = (g: GroupNode): GroupNode => withChildren(g, [...childrenOf(g), { or: [newCondition()] }])
export const removeChild = (g: GroupNode, index: number): GroupNode => withChildren(g, childrenOf(g).filter((_, i) => i !== index))
export const replaceChild = (g: GroupNode, index: number, node: QueryNode): GroupNode =>
  withChildren(g, childrenOf(g).map((c, i) => (i === index ? node : c)))
export const setGroupKind = (g: GroupNode, kind: 'and' | 'or'): GroupNode => (kind === 'and' ? { and: childrenOf(g) } : { or: childrenOf(g) })

/** Wraps the node in a not, or takes an existing not off. */
export const toggleNot = (n: QueryNode): QueryNode => (isNot(n) ? n.not : { not: n })

/** A new field starts over: its first operator and an empty value. */
export function setField(field: string, fields: CustomFieldDto[]): QueryCondition {
  const op = operatorsFor(field, fields)[0]
  return condition(field, op, defaultValue(op, fieldKind(field, fields)))
}

/** A new operator keeps the value when it takes the same kind of value. */
export function setOp(c: QueryCondition, op: QueryOp, fields: CustomFieldDto[]): QueryCondition {
  const keep = valueKind(op) === valueKind(c.op)
  return condition(c.field, op, keep ? c.value : defaultValue(op, fieldKind(c.field, fields)))
}

/** The stored filter as the builder's root group: none is an empty `and`, a lone node goes in one. */
export function asGroup(filter: QueryNode | null | undefined): GroupNode {
  if (!filter) return { and: [] }
  return isGroup(filter) ? filter : { and: [filter] }
}

/** The builder's root as the filter sent: an empty group is no filter. */
export const toFilter = (g: GroupNode): QueryNode | null => (childrenOf(g).length ? g : null)

/** The columns the backend shows when a query names none. */
export const DEFAULT_COLUMNS = ['key', 'title', 'type', 'state', 'assignee']

/** The query as run: the group-by field joins the columns, so each row carries the value its group is matched on. */
export function queryToRun(q: QueryDto): QueryDto {
  const columns = q.columns?.length ? q.columns : DEFAULT_COLUMNS
  if (!q.groupBy || columns.includes(q.groupBy)) return q
  return { ...q, columns: [...columns, q.groupBy] }
}

// Results.

export interface ResultEntry {
  key: string
  row?: QueryRowDto
  group?: QueryGroupDto
  depth: number
}

/** Rows depth-first under their parents (tree mode): a row whose parent is not in the list is a root. */
export function nestRows(rows: QueryRowDto[]): { row: QueryRowDto; depth: number }[] {
  const ids = new Set(rows.map((r) => r.id))
  const byParent = new Map<string | null, QueryRowDto[]>()
  for (const r of rows) {
    const parent = r.parentId && ids.has(r.parentId) ? r.parentId : null
    byParent.set(parent, [...(byParent.get(parent) ?? []), r])
  }
  const out: { row: QueryRowDto; depth: number }[] = []
  const walk = (parent: string | null, depth: number) => {
    for (const row of byParent.get(parent) ?? []) {
      out.push({ row, depth })
      walk(row.id, depth + 1)
    }
  }
  walk(null, 0)
  return out
}

const sameValue = (a: unknown, b: unknown) => String(a ?? '') === String(b ?? '')

/** The table's lines: group headers each followed by its rows, or just the rows; tree mode indents them. */
export function resultEntries(result: QueryResultDto, groupBy: string | null | undefined): ResultEntry[] {
  const tree = result.query.mode === 'tree'
  const lines = (rows: QueryRowDto[]) =>
    (tree ? nestRows(rows) : rows.map((row) => ({ row, depth: 0 }))).map(({ row, depth }) => ({ key: row.id, row, depth }))
  if (!result.groups || !groupBy) return lines(result.rows)
  return result.groups.flatMap((group) => [
    { key: `group:${String(group.value)}`, group, depth: 0 },
    ...lines(result.rows.filter((r) => sameValue(r.values[groupBy], group.value))),
  ])
}

export const csvCell = (v: unknown) => {
  const text = v == null ? '' : String(v)
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text
}

/** The rows as CSV (RFC 4180): a header of column labels, then one line per row. Groups are not exported. */
export function buildCsv(columns: QueryColumnDto[], rows: QueryRowDto[]): string {
  const lines = [columns.map((c) => csvCell(c.label)), ...rows.map((r) => columns.map((c) => csvCell(r.values[c.field])))]
  return lines.map((l) => l.join(',')).join('\r\n')
}
