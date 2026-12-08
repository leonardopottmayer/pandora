import { useSyncExternalStore } from 'react'

// The project the Projects screens are on, shared by them and the sidebar: switching it on one screen carries to the
// others. Remembered in this browser, like the Finances eye.
const KEY = 'pandora.projects.last'
const listeners = new Set<() => void>()

function read(): string | null {
  try {
    return localStorage.getItem(KEY)
  } catch {
    return null
  }
}

let current = read()

export function setCurrentProject(key: string) {
  if (key === current) return
  current = key
  try {
    localStorage.setItem(KEY, key)
  } catch {
    // Storage blocked: the choice still holds until the page reloads.
  }
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export const useCurrentProject = () => useSyncExternalStore(subscribe, () => current)
