import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { columnsOf, dbTableType, foreignKeysOf } from './dbtable'

const table = (columns: object[]): BoardItem =>
  ({ id: 't', type: 'dbtable', x: 0, y: 0, w: 280, h: 82, rotation: 0, z: 1, data: { name: 'order', columns } }) as BoardItem

describe('dbtable', () => {
  const item = table([{ id: 'a', name: 'id', type: 'bigint', pk: true }, { id: 'b', name: 'customer_id' }])

  it('keeps column names unique and not empty', () => {
    expect(dbTableType.withTitle!(item, 'n:b', 'ID')).toBe(item.data)
    expect(dbTableType.withTitle!(item, 'n:b', ' ')).toBe(item.data)
    expect(columnsOf({ ...item, data: dbTableType.withTitle!(item, 'n:b', 'buyer_id') })[1].name).toBe('buyer_id')
  })

  it('tabs name → type → next name and adds a column on Enter in the last row', () => {
    expect(dbTableType.nextTitle!(item, 'name', 'tab')).toEqual({ key: 'n:a' })
    expect(dbTableType.nextTitle!(item, 'n:a', 'tab')).toEqual({ key: 't:a' })
    expect(dbTableType.nextTitle!(item, 't:a', 'tab')).toEqual({ key: 'n:b' })
    expect(dbTableType.nextTitle!(item, 'n:a', 'enter')).toBeNull()
    const added = dbTableType.nextTitle!(item, 'n:b', 'enter')!
    const columns = columnsOf({ ...item, data: added.data! })
    expect(columns.map((c) => c.name)).toEqual(['id', 'customer_id', 'column_3'])
    expect(added.key).toBe(`n:${columns[2].id}`)
  })

  it('reads foreign keys from the references', () => {
    const link = { id: 'r', type: 'connector', z: 2, data: { from: { item: 't' }, to: { item: 'p' }, reference: { columns: [{ from: 'b', to: 'x' }] } } } as unknown as BoardItem
    expect([...foreignKeysOf([item, link]).get('t')!]).toEqual(['b'])
  })
})
