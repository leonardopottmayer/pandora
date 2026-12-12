import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { brokenReferences, columnsOf, dbTableType, foreignKeysOf, newReference, referenceShape } from './dbtable'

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

  it('works out the ends from the FK columns', () => {
    const ref = { columns: [{ from: 'b', to: 'x' }] }
    expect(referenceShape(ref, item)).toEqual({ parentEnd: 'er-zero-one', childEnd: 'er-zero-many', identifying: false })
    const strict = table([{ id: 'a', name: 'id', pk: true }, { id: 'b', name: 'customer_id', nn: true, uk: true }])
    expect(referenceShape(ref, strict)).toEqual({ parentEnd: 'er-one', childEnd: 'er-zero-one', identifying: false })
    const line = table([{ id: 'a', name: 'order_id', pk: true }, { id: 'b', name: 'product_id', pk: true }])
    expect(referenceShape(ref, line)).toMatchObject({ parentEnd: 'er-one', childEnd: 'er-zero-many', identifying: true })
  })

  it('drops pairs of removed columns, and a reference left with none', () => {
    const parent = { ...table([{ id: 'x', name: 'id' }]), id: 'p' }
    const link = (pairs: object[]) => ({ id: 'r', type: 'connector', z: 2, data: { from: { item: 't' }, to: { item: 'p' }, reference: { columns: pairs } } }) as unknown as BoardItem
    const find = (id: string) => ({ t: item, p: parent })[id]
    expect(brokenReferences([link([{ from: 'b', to: 'x' }])], find)).toEqual({ patches: [], removed: [] })
    expect(brokenReferences([link([{ from: 'b', to: 'x' }, { from: 'gone', to: 'x' }])], find).patches[0].after.data!.reference).toEqual({ columns: [{ from: 'b', to: 'x' }] })
    expect(brokenReferences([link([{ from: 'gone', to: 'x' }])], find).removed).toHaveLength(1)
  })

  it('makes the FK a drag asks for', () => {
    const parent = { ...table([{ id: 'x', name: 'id', type: 'bigserial', pk: true }, { id: 'y', name: 'code', type: 'text' }]), id: 'p', x: 500, data: { name: 'customer', columns: [{ id: 'x', name: 'id', type: 'bigserial', pk: true }, { id: 'y', name: 'code', type: 'text' }] } }
    // From the child's header to the parent's header: a new NOT NULL column to the parent's PK, its type unserialized.
    const made = newReference(item, parent, { x: 10, y: 5 }, { x: 510, y: 5 })!
    const added = columnsOf({ ...item, data: made.childData! }).at(-1)!
    expect(added).toMatchObject({ name: 'customer_id_2', type: 'bigint', nn: true }) // customer_id is taken
    expect(made.reference.columns).toEqual([{ from: added.id, to: 'x' }])
    // From a child column to a parent column: that pair, nothing added.
    expect(newReference(item, parent, { x: 10, y: 34 + 24 + 5 }, { x: 510, y: 34 + 24 + 5 })).toEqual({ reference: { columns: [{ from: 'b', to: 'y' }] } })
  })
})
