import { useCallback, useEffect, useRef, useState } from 'react'
import { ApiResponseError } from '@/lib/api/envelope'
import type { BoardDocument } from '../engine/model'
import { saveContent, saveContentOnExit } from '../services/whiteboards.service'

export type SaveStatus = 'saved' | 'unsaved' | 'saving' | 'error' | 'conflict'

const DELAY = 1500
const RETRY = 5000

/**
 * Saves the board 1.5 s after the last change, one save at a time (spec §3). A stale version stops saving and
 * reports a conflict; the page offers a reload. Closing the page sends the last change with keepalive.
 */
export function useAutosave(
  boardId: string,
  initialVersion: number,
  read: () => BoardDocument | null,
  enabled: boolean,
  onSaved: (version: number) => void = () => {},
) {
  const [status, setStatus] = useState<SaveStatus>('saved')
  const version = useRef(initialVersion)
  const dirty = useRef(false)
  const saving = useRef(false)
  const stopped = useRef(false)
  const timer = useRef<number>(0)
  // The save schedules itself again (retry, changes made while saving) through this ref.
  const again = useRef<() => void>(() => {})

  const save = useCallback(async () => {
    window.clearTimeout(timer.current)
    if (saving.current || !dirty.current || stopped.current) return
    const document = read()
    if (!document) return
    saving.current = true
    dirty.current = false
    setStatus('saving')
    try {
      version.current = (await saveContent(boardId, document, version.current)).version
      setStatus(dirty.current ? 'unsaved' : 'saved')
      onSaved(version.current)
    } catch (err) {
      dirty.current = true
      if (err instanceof ApiResponseError && err.code === 'Whiteboards.VersionConflict') {
        stopped.current = true
        setStatus('conflict')
      } else {
        setStatus('error')
        timer.current = window.setTimeout(() => again.current(), RETRY)
      }
    } finally {
      saving.current = false
    }
    if (dirty.current && !stopped.current) timer.current = window.setTimeout(() => again.current(), DELAY)
  }, [boardId, read, onSaved])

  useEffect(() => {
    again.current = () => void save()
  }, [save])

  const changed = useCallback(() => {
    if (!enabled || stopped.current) return
    dirty.current = true
    setStatus((s) => (s === 'saving' ? s : 'unsaved'))
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => void save(), DELAY)
  }, [enabled, save])

  useEffect(() => {
    if (!enabled) return
    // Hidden tab: a normal save (the page lives on). Page closing: keepalive, the only request that outlives it.
    const onHidden = () => document.visibilityState === 'hidden' && void save()
    const onExit = () => {
      const document = dirty.current && !stopped.current && !saving.current ? read() : null
      if (document) saveContentOnExit(boardId, document, version.current)
    }
    const onBeforeUnload = (e: BeforeUnloadEvent) => {
      if (dirty.current && !stopped.current) e.preventDefault()
    }
    document.addEventListener('visibilitychange', onHidden)
    window.addEventListener('pagehide', onExit)
    window.addEventListener('beforeunload', onBeforeUnload)
    return () => {
      document.removeEventListener('visibilitychange', onHidden)
      window.removeEventListener('pagehide', onExit)
      window.removeEventListener('beforeunload', onBeforeUnload)
      window.clearTimeout(timer.current)
      // Leaving the board inside the app: the request finishes on its own.
      void save()
    }
  }, [enabled, boardId, read, save])

  return { status, changed, saveNow: save }
}
