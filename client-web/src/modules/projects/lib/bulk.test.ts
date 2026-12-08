import { describe, expect, it } from 'vitest'
import { CLEAR, bulkPayload, hasChanges, sharedType } from './bulk'

describe('bulkPayload', () => {
  it('sends only the touched fields', () => {
    expect(bulkPayload(['PAN-1'], { iterationId: 'it2', addTags: ['ui'], removeTags: [] }, 'me')).toEqual({
      itemKeys: ['PAN-1'],
      changes: { iterationId: 'it2', addTags: ['ui'] },
    })
  })

  it('puts cleared fields in the clear list and resolves "me"', () => {
    const body = bulkPayload(['PAN-1', 'PAN-2'], { assignee: CLEAR, priority: CLEAR, areaId: CLEAR, releaseId: 'r1', parentKey: CLEAR }, 'u1')
    expect(body).toEqual({ itemKeys: ['PAN-1', 'PAN-2'], changes: { releaseId: 'r1' }, clear: ['assignee', 'area', 'priority', 'parent'] })
    expect(bulkPayload(['PAN-1'], { assignee: 'me' }, 'u1').changes).toEqual({ assigneeId: 'u1' })
  })

  it('sends the reason only with a state, and a custom field with its value or null', () => {
    expect(bulkPayload(['A'], { reason: 'Fixed' }, undefined).changes).toEqual({})
    expect(bulkPayload(['A'], { stateId: 's', reason: ' Fixed ' }, undefined).changes).toEqual({ stateId: 's', reason: 'Fixed' })
    expect(bulkPayload(['A'], { customFieldId: 'f', customValue: 4 }, undefined).changes).toEqual({ custom: { f: 4 } })
    expect(bulkPayload(['A'], { customFieldId: 'f' }, undefined).changes).toEqual({ custom: { f: null } })
  })

  it('tells when nothing changes', () => {
    expect(hasChanges(bulkPayload(['A'], {}, 'u'))).toBe(false)
    expect(hasChanges(bulkPayload(['A'], { priority: CLEAR }, 'u'))).toBe(true)
  })
})

describe('sharedType', () => {
  it('is the type only when every item has it', () => {
    expect(sharedType(['bug', 'bug'])).toBe('bug')
    expect(sharedType(['bug', 'task'])).toBeUndefined()
    expect(sharedType([])).toBeUndefined()
  })
})
