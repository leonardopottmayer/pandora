import { describe, expect, it } from 'vitest'
import { registerBuiltins } from '../builtins'
import type { BoardItem } from '../model'
import { itemType } from '../registry'

const para = (text: string) => [{ type: 'paragraph', content: [{ text }] }]

describe('shape compartments', () => {
  registerBuiltins()
  const type = itemType('shape')
  const cls = { id: 'c', type: 'shape', x: 0, y: 0, w: 200, h: 160, rotation: 0, z: 1, data: { shape: 'uml.class' } } as BoardItem

  it('keeps each section text apart from the name, and drops an emptied one', () => {
    const named = { ...cls, data: type.withSlotText!(cls, 'text', para('Pedido') as never) }
    const typed = { ...named, data: type.withSlotText!(named, 'methods', para('fechar()') as never) }
    expect(type.slotText!(typed, 'text')).toEqual(para('Pedido'))
    expect(type.slotText!(typed, 'methods')).toEqual(para('fechar()'))
    expect(type.withSlotText!(typed, 'methods', []).sections).toBeUndefined()
  })

  it('has no slots for a shape without compartments', () => {
    const fit = { layout: null as never, measure: null as never, family: 'x' }
    expect(type.slots!({ ...cls, data: { shape: 'basic.rectangle' } }, fit)).toEqual([])
  })
})
