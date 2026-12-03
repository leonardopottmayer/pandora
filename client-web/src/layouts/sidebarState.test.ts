import { beforeEach, describe, expect, it } from 'vitest'
import { loadCollapsed, saveCollapsed } from './sidebarState'

describe('sidebarState', () => {
  beforeEach(() => localStorage.clear())

  it('starts expanded', () => {
    expect(loadCollapsed()).toBe(false)
  })

  it('remembers being collapsed', () => {
    saveCollapsed(true)
    expect(loadCollapsed()).toBe(true)

    saveCollapsed(false)
    expect(loadCollapsed()).toBe(false)
  })
})
