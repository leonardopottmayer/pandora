import type { BulkChanges, BulkClear, BulkEditRequest, CustomValue } from '../models'

/** A select's value meaning "clear the field on every item". */
export const CLEAR = '__clear__'

/** The bulk drawer's fields; undefined means untouched, CLEAR clears. */
export interface BulkForm {
  stateId?: string
  reason?: string
  assignee?: 'me' | typeof CLEAR
  iterationId?: string
  areaId?: string
  releaseId?: string
  priority?: number | typeof CLEAR
  parentKey?: string
  addTags?: string[]
  removeTags?: string[]
  customFieldId?: string
  /** Already in the API's shape; null clears the field. */
  customValue?: CustomValue | null
}

/** Only the fields the user touched become changes; CLEAR goes to the clear list. */
export function bulkPayload(itemKeys: string[], form: BulkForm, meId: string | undefined): BulkEditRequest {
  const changes: BulkChanges = {}
  const clear: BulkClear[] = []
  const set = <K extends keyof BulkChanges>(key: K, value: BulkChanges[K] | typeof CLEAR | undefined, cleared: BulkClear) => {
    if (value === CLEAR) clear.push(cleared)
    else if (value !== undefined && value !== null && value !== '') changes[key] = value
  }

  if (form.stateId) changes.stateId = form.stateId
  if (form.stateId && form.reason?.trim()) changes.reason = form.reason.trim()
  if (form.assignee === 'me' && meId) changes.assigneeId = meId
  if (form.assignee === CLEAR) clear.push('assignee')
  set('iterationId', form.iterationId, 'iteration')
  set('areaId', form.areaId, 'area')
  set('releaseId', form.releaseId, 'release')
  set('priority', form.priority, 'priority')
  set('parentKey', form.parentKey?.trim(), 'parent')
  if (form.addTags?.length) changes.addTags = form.addTags
  if (form.removeTags?.length) changes.removeTags = form.removeTags
  if (form.customFieldId) changes.custom = { [form.customFieldId]: form.customValue ?? null }

  return clear.length ? { itemKeys, changes, clear } : { itemKeys, changes }
}

/** Whether the form changes anything. */
export const hasChanges = (body: BulkEditRequest) => Object.keys(body.changes).length > 0 || !!body.clear?.length

/** The one type every selected item has, else undefined: only then can the state change. */
export function sharedType(typeIds: string[]): string | undefined {
  const set = new Set(typeIds)
  return set.size === 1 ? typeIds[0] : undefined
}
