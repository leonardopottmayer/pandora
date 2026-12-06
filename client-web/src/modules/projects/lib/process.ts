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
