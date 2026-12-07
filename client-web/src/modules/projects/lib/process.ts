import type { ItemTypeDto, ProjectDetailDto, StateDto, WorkItemSummaryDto } from '../models'

/** Lookups over a project's process: an item's type and state by id. */
export function processLookup(detail: ProjectDetailDto | undefined) {
  const types = new Map<string, ItemTypeDto>(detail?.types.map((t) => [t.id, t]) ?? [])
  const states = new Map<string, StateDto>(detail?.types.flatMap((t) => t.states.map((s) => [s.id, s] as const)) ?? [])
  return {
    types,
    typeOf: (item: Pick<WorkItemSummaryDto, 'itemTypeId'>) => types.get(item.itemTypeId),
    stateOf: (item: Pick<WorkItemSummaryDto, 'stateId'>) => states.get(item.stateId),
    /** Items that can hold an item of `typeId`. */
    parentsFor: (typeId: string, items: WorkItemSummaryDto[]) => {
      const allowed = new Set(types.get(typeId)?.allowedParentTypeIds ?? [])
      return items.filter((i) => allowed.has(i.itemTypeId))
    },
  }
}

/** The ids in a new order, with the one at `index` moved by `delta` (−1 up, +1 down); out of bounds keeps it. */
export function moveId(ids: string[], index: number, delta: number): string[] {
  const target = index + delta
  if (target < 0 || target >= ids.length) return ids
  const next = [...ids]
  ;[next[index], next[target]] = [next[target], next[index]]
  return next
}

/** The states an item of `type` can move to from `fromStateId`: all of them on create or with no transitions. */
export function allowedStates(type: ItemTypeDto | undefined, fromStateId: string | null): StateDto[] {
  if (!type) return []
  if (!fromStateId || type.transitions.length === 0) return type.states
  return type.states.filter(
    (s) => s.id === fromStateId || type.transitions.some((tr) => tr.fromStateId === fromStateId && tr.toStateId === s.id),
  )
}

/** The reasons the move from one state to another offers; none when the state stays. */
export function reasonsFor(type: ItemTypeDto | undefined, fromStateId: string | null, toStateId: string | undefined): string[] {
  if (!type || !fromStateId || !toStateId || fromStateId === toStateId) return []
  return type.transitions.find((tr) => tr.fromStateId === fromStateId && tr.toStateId === toStateId)?.reasons ?? []
}
