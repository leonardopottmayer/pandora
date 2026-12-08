import { describe, expect, it } from 'vitest'
import type { CustomFieldDto, QueryResultDto, QueryRowDto } from '../models'
import {
  addCondition,
  addGroup,
  asGroup,
  buildCsv,
  childrenOf,
  fieldKind,
  nestRows,
  operatorsFor,
  queryToRun,
  removeChild,
  replaceChild,
  resultEntries,
  setField,
  setGroupKind,
  setOp,
  toFilter,
  toggleNot,
  valueKind,
} from './queries'

const fields = [
  { id: 'f1', name: 'Severity', type: 'single-select', config: {}, position: 0 },
  { id: 'f2', name: 'Hours', type: 'decimal', config: {}, position: 1 },
] as CustomFieldDto[]

const row = (id: string, parentId: string | null, values: QueryRowDto['values'] = {}, matched = true): QueryRowDto => ({
  id,
  key: id.toUpperCase(),
  parentId,
  matched,
  values,
})

describe('the filter tree', () => {
  it('adds, replaces and removes children without touching the original', () => {
    const root = { and: [] }
    const one = addCondition(root)
    const two = addGroup(one)
    expect(root).toEqual({ and: [] })
    expect(two).toEqual({ and: [{ field: 'title', op: 'contains', value: '' }, { or: [{ field: 'title', op: 'contains', value: '' }] }] })
    const replaced = replaceChild(two, 0, { field: 'type', op: 'eq', value: 'Bug' })
    expect(replaced).toEqual({ and: [{ field: 'type', op: 'eq', value: 'Bug' }, childrenOf(two)[1]] })
    expect(removeChild(replaced, 1)).toEqual({ and: [{ field: 'type', op: 'eq', value: 'Bug' }] })
    expect(setGroupKind(replaced, 'or')).toEqual({ or: childrenOf(replaced) })
  })

  it('wraps a node in not and takes it off again', () => {
    const c = { field: 'tags', op: 'contains' as const, value: 'wontfix' }
    expect(toggleNot(c)).toEqual({ not: c })
    expect(toggleNot(toggleNot(c))).toBe(c)
  })

  it('resets the operator and value when the field changes', () => {
    expect(setField('priority', fields)).toEqual({ field: 'priority', op: 'eq', value: null })
    expect(setField('state', fields)).toEqual({ field: 'state', op: 'eq', value: '' })
    expect(setField('children', fields)).toEqual({ field: 'children', op: 'match', value: { and: [] } })
    expect(setField('hasChildren', fields)).toEqual({ field: 'hasChildren', op: 'eq', value: true })
  })

  it('keeps the value when the new operator takes the same kind, else starts over', () => {
    const c = { field: 'title', op: 'contains' as const, value: 'login' }
    expect(setOp(c, 'starts-with', fields)).toEqual({ field: 'title', op: 'starts-with', value: 'login' })
    expect(setOp(c, 'in', fields)).toEqual({ field: 'title', op: 'in', value: [] })
    expect(setOp(c, 'empty', fields)).toEqual({ field: 'title', op: 'empty' })
  })

  it('wraps a lone node in a group and sends an empty group as no filter', () => {
    const c = { field: 'type', op: 'eq' as const, value: 'Bug' }
    expect(asGroup(null)).toEqual({ and: [] })
    expect(asGroup(c)).toEqual({ and: [c] })
    expect(asGroup({ or: [c] })).toEqual({ or: [c] })
    expect(toFilter({ and: [] })).toBeNull()
    expect(toFilter({ and: [c] })).toEqual({ and: [c] })
  })
})

describe('operators and values', () => {
  it('offers operators by the field kind, history ones only where the history answers', () => {
    expect(operatorsFor('title', fields)).toContain('starts-with')
    expect(operatorsFor('priority', fields)).toContain('between')
    expect(operatorsFor('iteration', fields)).toEqual(expect.arrayContaining(['under', 'was-ever', 'changed-since']))
    expect(operatorsFor('category', fields)).toContain('was-ever')
    expect(operatorsFor('category', fields)).not.toContain('changed-since')
    expect(operatorsFor('type', fields)).not.toContain('was-ever')
    expect(operatorsFor('linked:blocked-by', fields)).toEqual(['match'])
    expect(operatorsFor('parent', fields)).toContain('match')
  })

  it('reads custom fields by their type', () => {
    expect(fieldKind('custom:f1', fields)).toBe('choice')
    expect(fieldKind('custom:f2', fields)).toBe('number')
    expect(operatorsFor('custom:f2', fields)).toContain('gt')
  })

  it('maps operators to the value they take', () => {
    expect(valueKind('empty')).toBe('none')
    expect(valueKind('not-in')).toBe('list')
    expect(valueKind('between')).toBe('range')
    expect(valueKind('changed-since')).toBe('date')
    expect(valueKind('match')).toBe('node')
    expect(valueKind('was-ever')).toBe('single')
  })
})

describe('queryToRun', () => {
  it('adds the group-by field to the columns when missing', () => {
    expect(queryToRun({ groupBy: 'priority' }).columns).toEqual(['key', 'title', 'type', 'state', 'assignee', 'priority'])
    expect(queryToRun({ groupBy: 'state', columns: ['key'] }).columns).toEqual(['key', 'state'])
    const q = { groupBy: 'state', columns: ['state'] }
    expect(queryToRun(q)).toBe(q)
  })
})

describe('results', () => {
  it('nests rows under their parents depth-first; an orphan is a root', () => {
    const rows = [row('a', null), row('c', 'b'), row('b', 'a'), row('d', 'gone')]
    expect(nestRows(rows).map((e) => `${e.row.id}${e.depth}`)).toEqual(['a0', 'b1', 'c2', 'd0'])
  })

  it('puts each group header before its rows', () => {
    const result = {
      query: { mode: 'flat' },
      rows: [row('a', null, { state: 'Active' }), row('b', null, { state: null }), row('c', null, { state: 'Active' })],
      groups: [
        { value: 'Active', count: 2, sums: {} },
        { value: null, count: 1, sums: {} },
      ],
    } as unknown as QueryResultDto
    expect(resultEntries(result, 'state').map((e) => e.key)).toEqual(['group:Active', 'a', 'c', 'group:null', 'b'])
    expect(resultEntries({ ...result, groups: null }, 'state').map((e) => e.key)).toEqual(['a', 'b', 'c'])
  })

  it('builds CSV with quoting and without groups', () => {
    const columns = [
      { field: 'key', label: 'Key' },
      { field: 'title', label: 'Title, full' },
      { field: 'points', label: 'Points' },
    ]
    const csv = buildCsv(columns, [row('a', null, { key: 'PAN-1', title: 'Say "hi"', points: 3 }), row('b', null, { key: 'PAN-2', title: 'two\nlines', points: null })])
    expect(csv).toBe('Key,"Title, full",Points\r\nPAN-1,"Say ""hi""",3\r\nPAN-2,"two\nlines",')
  })
})
