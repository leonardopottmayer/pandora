import { describe, expect, it } from 'vitest'
import dayjs from 'dayjs'
import type { TFunction } from 'i18next'
import type { CustomFieldDto, ItemTypeDto } from '../models'
import { changedCustom, fromFormValue, historyLabel, toFormValue, typeFields } from './customFields'

const field = (id: string, name = id) => ({ id, name, type: 'text', config: {}, position: 0 }) as CustomFieldDto

describe('typeFields', () => {
  it('orders by position and drops fields that are gone', () => {
    const type = {
      fields: [
        { fieldId: 'b', isRequired: false, defaultValue: null, position: 1 },
        { fieldId: 'gone', isRequired: false, defaultValue: null, position: 2 },
        { fieldId: 'a', isRequired: true, defaultValue: null, position: 0 },
      ],
    } as unknown as ItemTypeDto

    expect(typeFields(type, [field('a'), field('b')]).map((f) => f.field.id)).toEqual(['a', 'b'])
  })
})

describe('form values', () => {
  it('turns dates into Dayjs and back', () => {
    expect(fromFormValue('date', toFormValue('date', '2026-12-06'))).toBe('2026-12-06')
    const at = fromFormValue('date-time', dayjs('2026-12-06T10:30:00-03:00')) as string
    expect(dayjs(at).valueOf()).toBe(dayjs('2026-12-06T13:30:00Z').valueOf())
  })

  it('treats empty as no value', () => {
    expect(toFormValue('text', null)).toBeUndefined()
    expect(fromFormValue('text', '  ')).toBeNull()
    expect(fromFormValue('multi-select', [])).toBeNull()
    expect(fromFormValue('number', undefined)).toBeNull()
  })

  it('keeps numbers, booleans and lists', () => {
    expect(fromFormValue('number', 0)).toBe(0)
    expect(fromFormValue('boolean', false)).toBe(false)
    expect(fromFormValue('multi-select', ['x'])).toEqual(['x'])
    expect(fromFormValue('text', ' hi ')).toBe('hi')
  })
})

describe('changedCustom', () => {
  it('sends only the changed keys, null for the cleared ones', () => {
    const original = { a: 'same', b: 3, c: ['x'] }

    expect(changedCustom(original, { a: 'same', b: null, c: ['x', 'y'], d: null })).toEqual({ b: null, c: ['x', 'y'] })
  })
})

describe('historyLabel', () => {
  const t = ((key: string, opts?: { defaultValue?: string }) => (key === 'projects.history.removedField' ? 'Removed field' : opts?.defaultValue ?? key)) as unknown as TFunction

  it('names custom fields and falls back when removed', () => {
    expect(historyLabel('custom:a', [field('a', 'Risk')], t)).toBe('Risk')
    expect(historyLabel('custom:gone', [field('a')], t)).toBe('Removed field')
  })

  it('uses the system field keys otherwise', () => {
    expect(historyLabel('reason', [], t)).toBe('reason')
    expect(historyLabel('board:123', [], t)).toBe('projects.history.boardColumn')
  })
})
