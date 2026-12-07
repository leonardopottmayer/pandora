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
  /** Fractional rank: backlogs and board columns sort by it. */
  rank: string
  iterationId: string | null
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
  iterationId: string | null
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

// Boards (J3): kanban boards per backlog level, with a column tree, lanes and cards.
export type BoardKind = 'kanban' | 'sprint'

/** The system fields a card can show; custom field ids go in the same list. */
export const CARD_FIELDS = ['id', 'assignee', 'tags', 'storyPoints', 'remainingWork', 'childrenProgress', 'dueDate'] as const

export interface BoardSummaryDto {
  id: string
  backlogLevelId: string
  kind: BoardKind
  name: string
  isDefault: boolean
  position: number
}

export interface ColumnStateMapping {
  itemTypeId: string
  stateId: string
}

export interface BoardColumnDto {
  id: string
  parentId: string | null
  name: string
  color: string | null
  wipLimit: number | null
  definitionOfDone: string | null
  position: number
  isLeaf: boolean
  mappings: ColumnStateMapping[]
  /** Cards in the column's whole subtree. */
  cardCount: number
  children: BoardColumnDto[]
}

export interface BoardLaneDto {
  id: string
  name: string
  isDefault: boolean
  position: number
}

export interface BoardCardDto {
  itemId: string
  key: string
  title: string
  itemTypeId: string
  stateId: string
  columnId: string
  laneId: string
  version: number
  rank: string
  assigneeId: string | null
  tags: string[]
  storyPoints: number | null
  remainingWork: number | null
  dueDate: string | null
  childCount: number
  /** Children in a completed-category state. */
  childDoneCount: number
  custom: Record<string, CustomValue>
}

export interface BoardDto {
  id: string
  projectKey: string
  backlogLevelId: string
  kind: BoardKind
  name: string
  isDefault: boolean
  cardFields: string[]
  columns: BoardColumnDto[]
  lanes: BoardLaneDto[]
  cards: BoardCardDto[]
  unmappedStates: ColumnStateMapping[]
}

export interface ColumnRequest {
  name: string
  color: string | null
  wipLimit: number | null
  definitionOfDone: string | null
}

export interface MoveCardRequest {
  itemId: string
  version: number
  columnId: string
  laneId: string | null
  reason: string | null
  /** Sets the card's rank in the same call: it goes right after / right before these items. */
  afterItemId?: string
  beforeItemId?: string
}

// Planning (J4): backlogs by rank, iterations (a sprint is one with dates) and capacity.
export type IterationState = 'planned' | 'active' | 'closed'

export interface IterationDto {
  id: string
  parentId: string | null
  name: string
  startDate: string | null
  endDate: string | null
  goal: string | null
  state: IterationState
  /** The team's days off. */
  daysOff: string[]
  position: number
  /** "2026 › Q4 › Sprint 23". */
  path: string
  isSprint: boolean
  children: IterationDto[]
}

export interface IterationRequest {
  name: string
  startDate: string | null
  endDate: string | null
  goal: string | null
}

export interface BacklogItemDto {
  id: string
  key: string
  title: string
  itemTypeId: string
  stateId: string
  rank: string
  iterationId: string | null
  assigneeId: string | null
  storyPoints: number | null
  remainingWork: number | null
  parentId: string | null
  parentKey: string | null
  version: number
}

export interface BacklogDto {
  levelId: string
  items: BacklogItemDto[]
}

export interface CapacityRowDto {
  userId: string
  hoursPerDay: number
  daysOff: string[]
  capacityHours: number
}

export interface PlannedRowDto {
  /** Null: the work nobody is assigned to. */
  userId: string | null
  remainingWork: number
}

export interface SprintDto {
  iteration: IterationDto
  workingDays: number
  capacity: CapacityRowDto[]
  planned: PlannedRowDto[]
  totalCapacityHours: number
  totalRemainingWork: number
  totalStoryPoints: number
  items: BacklogItemDto[]
}

export interface CapacityRequest {
  userId: string
  hoursPerDay: number
  daysOff: string[]
}

export interface MemberDto {
  userId: string
  role: ProjectRole
  isMe: boolean
}
