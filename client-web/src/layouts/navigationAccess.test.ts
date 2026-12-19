import { describe, expect, it } from 'vitest'
import { accessOf } from '@/modules/identity/lib/access'
import { navigationModules } from './navigation'
import { mobileShortcuts, routeAccess, visibleModules } from './navigationAccess'

const member = accessOf({
  id: 'u1',
  name: 'Leo',
  email: 'leo@x.com',
  username: 'leo',
  permissions: ['finances.accounts.read', 'notes.spaces.read'],
}, (feature) => ['finances', 'notes'].includes(feature))

describe('visibleModules', () => {
  it('keeps the screens the user may open and drops empty or switched-off modules', () => {
    const keys = visibleModules(navigationModules, member).map((m) => [m.key, m.screens.map((s) => s.key)])
    expect(keys).toEqual([
      ['dashboard', ['home']],
      ['finances', ['fin-accounts', 'fin-calculator']],
      ['notes', ['notes-spaces']],
      ['account', ['profile', 'security', 'api-keys', 'settings']],
    ])
  })

  it('shows everything while the access is unknown', () => {
    expect(visibleModules(navigationModules, null)).toHaveLength(navigationModules.length)
  })
})

describe('routeAccess', () => {
  it('judges a path by the screen it falls under', () => {
    expect(routeAccess(navigationModules, '/finances/accounts/42', member)).toBe('allowed')
    expect(routeAccess(navigationModules, '/finances/cards', member)).toBe('forbidden')
    expect(routeAccess(navigationModules, '/agenda/settings', member)).toBe('feature-off')
    expect(routeAccess(navigationModules, '/admin/users', member)).toBe('forbidden')
    expect(routeAccess(navigationModules, '/account/password', member)).toBe('allowed')
    expect(routeAccess(navigationModules, '/', member)).toBe('allowed')
  })
})

describe('mobileShortcuts', () => {
  const visible = visibleModules(navigationModules, member)

  it('uses the defaults the user may open when nothing was picked', () => {
    expect(mobileShortcuts(visible, null).map((s) => s.key)).toEqual(['home', 'notes-spaces'])
  })

  it('keeps the picked order, skips what is gone and stops at four', () => {
    const keys = ['notes-spaces', 'gone', 'fin-accounts', 'home', 'profile', 'settings']
    expect(mobileShortcuts(visible, keys).map((s) => s.key)).toEqual(['notes-spaces', 'fin-accounts', 'home', 'profile'])
  })

  it("names a module's first screen after the module", () => {
    expect(mobileShortcuts(visible, ['notes-spaces']).map((s) => s.labelKey)).toEqual(['nav.notes'])
  })
})
