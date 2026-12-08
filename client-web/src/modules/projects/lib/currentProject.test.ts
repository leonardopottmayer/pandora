import { describe, expect, it } from 'vitest'
import { act, renderHook } from '@testing-library/react'
import { setCurrentProject, useCurrentProject } from './currentProject'

describe('currentProject', () => {
  it('is shared: switching it on one screen updates every screen that reads it, and the browser remembers it', () => {
    const a = renderHook(() => useCurrentProject())
    const b = renderHook(() => useCurrentProject())
    act(() => setCurrentProject('PAN'))
    act(() => setCurrentProject('OPS'))
    expect(a.result.current).toBe('OPS')
    expect(b.result.current).toBe('OPS')
    expect(localStorage.getItem('pandora.projects.last')).toBe('OPS')
  })
})
