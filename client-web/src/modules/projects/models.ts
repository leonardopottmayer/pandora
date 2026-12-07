export type ProcessTemplate = 'basic' | 'agile' | 'scrum'
export type ProjectRole = 'admin' | 'member' | 'reader'
export type StateCategory = 'proposed' | 'in-progress' | 'resolved' | 'completed' | 'removed'

export type FieldType =
  | 'text'
  | 'long-text'
  | 'number'
  | 'decimal'
  | 'date'
  | 'date-time'
  | 'boolean'
  | 'single-select'
  | 'multi-select'
  | 'url'
  | 'user'

export const PROCESS_TEMPLATES: ProcessTemplate[] = ['basic', 'agile', 'scrum']
export const STATE_CATEGORIES: StateCategory[] = ['proposed', 'in-progress', 'resolved', 'completed', 'removed']
export const FIELD_TYPES: FieldType[] = [
  'text', 'long-text', 'number', 'decimal', 'date', 'date-time', 'boolean', 'single-select', 'multi-select', 'url', 'user',
]
/** The system fields a type can hide; title, state and parent always show. */
export const HIDEABLE_FIELDS = [
  'description', 'acceptanceCriteria', 'priority', 'assignee', 'storyPoints', 'originalWork', 'remainingWork',
  'completedWork', 'startDate', 'dueDate', 'targetDate', 'tags',
] as const

export interface ProjectDto {
  id: string
  key: string
  name: string
  description: string | null
  template: ProcessTemplate
  role: ProjectRole
  archivedAt: string | null
  createdAt: string
  updatedAt: string | null
}

export interface BacklogLevelDto {
  id: string
  name: string
  kind: string
  position: number
}

export interface StateDto {
  id: string
  name: string
  color: string
  category: StateCategory
  position: number
}

export interface ItemTypeDto {
  id: string
  backlogLevelId: string
  name: string
  icon: string | null
  color: string
  allowedParentTypeIds: string[]
  descriptionTemplate: string | null
  hiddenSystemFields: string[]
  isEnabled: boolean
  position: number
  states: StateDto[]
  transitions: TransitionDto[]
  fields: ItemTypeFieldDto[]
}

export interface TransitionDto {
  fromStateId: string
  toStateId: string
  reasons: string[]
}

/** A custom field's value as JSON: string, number, boolean or a list of option ids. */
export type CustomValue = string | number | boolean | string[]

export interface ItemTypeFieldDto {
  fieldId: string
  isRequired: boolean
  defaultValue: CustomValue | null
  position: number
}

export interface SelectOption {
  id: string
  label: string
  color?: string | null
}

export interface FieldConfig {
  maxLength?: number
  min?: number
  max?: number
  options?: SelectOption[]
}

export interface CustomFieldDto {
  id: string
  name: string
  type: FieldType
  config: FieldConfig
  position: number
}

export interface ProjectDetailDto {
  project: ProjectDto
  levels: BacklogLevelDto[]
  types: ItemTypeDto[]
  fields: CustomFieldDto[]
}

export interface WorkItemSummaryDto {
  id: string
  key: string
  number: number
  itemTypeId: string
  parentId: string | null
  title: string
  stateId: string
  priority: number | null
  assigneeId: string | null
  storyPoints: number | null
  remainingWork: number | null
  dueDate: string | null
  tags: string[]
  createdAt: string
  updatedAt: string | null
}

export interface WorkItemDto extends WorkItemSummaryDto {
  projectId: string
  parentKey: string | null
  description: string | null
  descriptionText: string
  acceptanceCriteria: string | null
  acceptanceCriteriaText: string
  reporterId: string | null
  originalWork: number | null
  completedWork: number | null
  startDate: string | null
  targetDate: string | null
  reason: string | null
  custom: Record<string, CustomValue>
  version: number
  createdBy: string
  stateChangedAt: string
  closedAt: string | null
}

export interface CommentDto {
  id: string
  itemId: string
  authorId: string
  body: string | null
  bodyText: string
  createdAt: string
  editedAt: string | null
  deletedAt: string | null
}

export interface AttachmentDto {
  id: string
  itemId: string
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedBy: string
  createdAt: string
}

export interface FieldChange {
  field: string
  old: string | null
  new: string | null
}

export interface RevisionDto {
  id: string
  changedBy: string
  changedAt: string
  changes: FieldChange[]
}

export interface CreateProjectRequest {
  key: string
  name: string
  description?: string | null
  template: ProcessTemplate
}

export interface UpdateProjectRequest {
  name: string
  description?: string | null
}

/** The item's editable fields; rich text travels as a block document in a JSON string. */
export interface ItemFields {
  itemTypeId: string
  parentId: string | null
  stateId: string | null
  title: string
  description: string | null
  acceptanceCriteria: string | null
  priority: number | null
  assigneeId: string | null
  storyPoints: number | null
  originalWork: number | null
  remainingWork: number | null
  completedWork: number | null
  startDate: string | null
  dueDate: string | null
  targetDate: string | null
  tags: string[]
  reason: string | null
  /** Field id → value; on update only the keys sent change, null clears. */
  custom: Record<string, CustomValue | null>
}

export type CreateItemRequest = Partial<ItemFields> & Pick<ItemFields, 'itemTypeId' | 'title'>

export interface UpdateItemRequest extends ItemFields {
  version: number
  stateId: string
}

export interface TypeRequest {
  backlogLevelId: string
  name: string
  icon: string | null
  color: string
  allowedParentTypeIds: string[]
  descriptionTemplate: string | null
  hiddenSystemFields: string[]
}

export interface UpdateTypeRequest extends TypeRequest {
  isEnabled: boolean
}

export interface StateRequest {
  name: string
  color: string
  category: StateCategory
}

export interface FieldRequest {
  name: string
  type: FieldType
  config: FieldConfig
}

export interface TypeFieldRequest {
  fieldId: string
  isRequired: boolean
  defaultValue: CustomValue | null
}
