import type { ItemTypeDto, StateDto } from '../models'

/** The type's color as a small square before the item's key: the user picked it, so it is not a token. */
export function ItemTypeMark({ type }: { type: ItemTypeDto | undefined }) {
  return (
    <span
      aria-hidden
      className="inline-block h-2.5 w-2.5 shrink-0 rounded-sm"
      style={{ background: type?.color ?? 'transparent' }}
      title={type?.name}
    />
  )
}

/** A state with its color dot. */
export function StateLabel({ state }: { state: StateDto | undefined }) {
  if (!state) return null
  return (
    <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
      <span aria-hidden className="inline-block h-2 w-2 rounded-full" style={{ background: state.color }} />
      {state.name}
    </span>
  )
}
