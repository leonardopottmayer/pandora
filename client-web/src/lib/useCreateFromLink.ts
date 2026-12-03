import { useEffect, useRef } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'

/** Link state the search sends to open a screen's "new" form (`navigate(path, { state: { create: Date.now() } })`). */
export interface CreateLinkState {
  create?: number
}

/** Opens the screen's create form when it was reached through a "new …" action, then forgets it (no reopening on back). */
export function useCreateFromLink(open: () => void) {
  const location = useLocation()
  const navigate = useNavigate()
  const create = (location.state as CreateLinkState | null)?.create
  const openRef = useRef(open)
  useEffect(() => {
    openRef.current = open
  })

  useEffect(() => {
    if (!create) return
    openRef.current()
    navigate(`${location.pathname}${location.search}`, { replace: true, state: null })
  }, [create, navigate, location.pathname, location.search])
}
