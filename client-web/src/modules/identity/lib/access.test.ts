import { describe, expect, it } from 'vitest'
import { accessOf, allows } from './access'

const user = {
  id: 'u1',
  name: 'Leo',
  email: 'leo@x.com',
  username: 'leo',
  permissions: ['finances.cards.read'],
}
const flags = (feature: string) => feature === 'finances'

describe('access', () => {
  it('needs the feature on and the permission held', () => {
    const access = accessOf(user, flags)
    expect(allows(access, { feature: 'finances', permission: 'finances.cards.read' })).toBe(true)
    expect(allows(access, { feature: 'notes' })).toBe(false)
    expect(allows(access, { permission: 'finances.cards.delete' })).toBe(false)
    expect(allows(access, {})).toBe(true)
  })

  it('hides nothing while the access is unknown', () => {
    expect(accessOf(null, flags)).toBeNull()
    expect(accessOf({ ...user, permissions: undefined as unknown as string[] }, flags)).toBeNull()
    expect(allows(null, { feature: 'notes', permission: 'notes.pages.read' })).toBe(true)
  })
})
