import { describe, expect, it } from 'vitest'
import { catalogFromKeys } from './catalog'

describe('catalogFromKeys', () => {
  it('groups held keys by module and resource, each action needing its read when held', () => {
    expect(catalogFromKeys(['notes.pages.create', 'notes.pages.read', 'goals.goals.delete'])).toEqual([
      { key: 'goals', resources: [{ key: 'goals', feature: null, actions: [{ key: 'goals.goals.delete', action: 'delete', requires: [] }] }] },
      {
        key: 'notes',
        resources: [{
          key: 'pages',
          feature: null,
          actions: [
            { key: 'notes.pages.create', action: 'create', requires: ['notes.pages.read'] },
            { key: 'notes.pages.read', action: 'read', requires: [] },
          ],
        }],
      },
    ])
  })
})
