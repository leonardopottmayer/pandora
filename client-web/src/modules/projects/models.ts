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
  /** Keys the project had before a rename; they still open it and its items. */
  previousKeys: string[]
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
  iterationId: string | null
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
  areaId: string | null
  releaseId: string | null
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
  /** The file in the uploader's library; removing the attachment leaves it there. */
  libraryFileId: string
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
  /** A new key; the old one keeps working as an alias. */
  key?: string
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
  areaId: string | null
  releaseId: string | null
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
  /** The first matching style rule's color. */
  styleColor: string | null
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
  /** Only the cards matching it show; null shows them all. */
  filter: QueryNode | null
  styleRules: StyleRule[]
}

/** A card matching `filter` gets `color`; the first matching rule wins. */
export interface StyleRule {
  filter: QueryNode
  color: string
}

export interface UpdateBoardRequest {
  name: string
  cardFields: string[]
  filter: QueryNode | null
  styleRules: StyleRule[]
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

// Areas, releases, links, queries and bulk edit (J5).
export interface AreaDto {
  id: string
  parentId: string | null
  name: string
  position: number
  /** "Backend › Identity". */
  path: string
  children: AreaDto[]
}

export type ReleaseState = 'planned' | 'released' | 'archived'
export const RELEASE_STATES: ReleaseState[] = ['planned', 'released', 'archived']

export interface ReleaseDto {
  id: string
  name: string
  targetDate: string | null
  state: ReleaseState
  description: string | null
}

export interface ReleaseRequest {
  name: string
  targetDate: string | null
  state: ReleaseState
  description: string | null
}

export type LinkKind = 'related' | 'blocks' | 'duplicates' | 'predecessor'
export const LINK_KINDS: LinkKind[] = ['related', 'blocks', 'duplicates', 'predecessor']
/** The kinds a relation condition can follow: the stored ones and their inverses. */
export const LINK_RELATION_KINDS = [...LINK_KINDS, 'blocked-by', 'duplicated-by', 'successor'] as const

export interface ItemLinkDto {
  kind: LinkKind
  direction: 'outgoing' | 'incoming'
  /** "blocks", "blocked by". */
  label: string
  item: { id: string; key: string; title: string; itemTypeId: string; stateId: string }
}

export type QueryOp =
  | 'eq' | 'neq' | 'in' | 'not-in' | 'contains' | 'not-contains' | 'starts-with'
  | 'lt' | 'lte' | 'gt' | 'gte' | 'between' | 'empty' | 'not-empty'
  | 'under' | 'was-ever' | 'changed-since' | 'match'

export type QueryScalar = string | number | boolean | null
export interface QueryCondition {
  field: string
  op: QueryOp
  value?: QueryScalar | QueryScalar[] | QueryNode
}
export type QueryNode = { and: QueryNode[] } | { or: QueryNode[] } | { not: QueryNode } | QueryCondition

export interface QuerySort {
  field: string
  dir: 'asc' | 'desc'
}

export type QueryMode = 'flat' | 'tree'

export interface QueryDto {
  filter?: QueryNode | null
  sort?: QuerySort[]
  columns?: string[]
  groupBy?: string | null
  mode?: QueryMode
}

export interface QueryColumnDto {
  field: string
  label: string
}

export type QueryCell = string | number | null

export interface QueryRowDto {
  id: string
  key: string
  parentId: string | null
  /** False for an ancestor shown only to place a match in tree mode. */
  matched: boolean
  values: Record<string, QueryCell>
}

export interface QueryGroupDto {
  value: QueryCell
  count: number
  sums: Record<string, number>
}

export interface QueryResultDto {
  query: QueryDto
  text: string
  columns: QueryColumnDto[]
  rows: QueryRowDto[]
  groups: QueryGroupDto[] | null
  total: number
  truncated: boolean
}

export interface SavedQueryDto {
  id: string
  name: string
  query: QueryDto
  isShared: boolean
  ownerId: string
  isMine: boolean
}

export interface SavedQueryRequest {
  name: string
  query: QueryDto
  isShared: boolean
}

export type BulkClear = 'assignee' | 'iteration' | 'area' | 'release' | 'parent' | 'priority'

export interface BulkChanges {
  stateId?: string
  reason?: string
  assigneeId?: string
  iterationId?: string
  areaId?: string
  releaseId?: string
  priority?: number
  parentKey?: string
  addTags?: string[]
  removeTags?: string[]
  custom?: Record<string, CustomValue | null>
}

export interface BulkEditRequest {
  itemKeys: string[]
  changes: BulkChanges
  clear?: BulkClear[]
}

// Reports (J6): numbers replayed from the items' history, in the caller's time zone.

export type ReportMetric = 'points' | 'hours' | 'count'

export interface BurndownDayDto {
  day: string
  /** Null after today: only the ideal line is drawn there. */
  remaining: number | null
  completed: number | null
  scope: number | null
  ideal: number | null
}

export interface BurndownDto {
  metric: ReportMetric
  from: string
  to: string
  days: BurndownDayDto[]
}

export interface VelocitySprintDto {
  iterationId: string
  name: string
  startDate: string
  endDate: string
  committed: number
  completed: number
}

export interface VelocityDto {
  metric: ReportMetric
  sprints: VelocitySprintDto[]
  average: number
}

export interface FlowDayDto {
  day: string
  proposed: number
  inProgress: number
  resolved: number
  completed: number
}

export interface FlowDto {
  from: string
  to: string
  days: FlowDayDto[]
}

export interface PercentilesDto {
  p50: number
  p85: number
  p95: number
  average: number
}

export interface LeadCycleItemDto {
  id: string
  key: string
  title: string
  completedOn: string
  leadDays: number
  cycleDays: number | null
}

export interface LeadCycleDto {
  items: LeadCycleItemDto[]
  lead: PercentilesDto | null
  cycle: PercentilesDto | null
}

export interface TrendWeekDto {
  weekStart: string
  opened: number
  closed: number
  open: number
}

export interface TrendDto {
  weeks: TrendWeekDto[]
}

export type QueryChartKind = 'pie' | 'bar' | 'stacked-bar' | 'pivot' | 'trend'

export interface QueryChartPointDto {
  group: string | null
  split: string | null
  value: number
}

export interface QueryChartDto {
  chart: QueryChartKind
  groupBy: string | null
  splitBy: string | null
  aggregate: string
  series: QueryChartPointDto[]
  total: number
  /** A trend's flow; null for the other charts. */
  flow: FlowDto | null
}

// Dashboards and roadmap.

export type WidgetKind =
  | 'burndown'
  | 'burnup'
  | 'velocity'
  | 'cumulative-flow'
  | 'lead-cycle'
  | 'trend'
  | 'query-chart'
  | 'query-count'
  | 'query-list'

/** A widget's settings; which ones apply depends on its kind (see the J6 contract). */
export interface WidgetConfig {
  iterationId?: string | null
  releaseId?: string | null
  current?: boolean
  metric?: ReportMetric
  count?: number
  days?: number
  weeks?: number
  levelId?: string | null
  savedQueryId?: string | null
  chart?: QueryChartKind
  groupBy?: string | null
  splitBy?: string | null
  aggregate?: string
  limit?: number
}

export interface DashboardWidget {
  /** Empty for a widget not saved yet: the server gives it one. */
  id: string
  kind: WidgetKind
  title: string | null
  x: number
  y: number
  w: number
  h: number
  config: WidgetConfig
}

export interface DashboardSummaryDto {
  id: string
  name: string
  isShared: boolean
  ownerId: string
  isMine: boolean
  widgetCount: number
}

export interface DashboardDto {
  id: string
  name: string
  isShared: boolean
  ownerId: string
  isMine: boolean
  widgets: DashboardWidget[]
}

export interface DashboardRequest {
  name: string
  isShared: boolean
  widgets: DashboardWidget[]
}

export interface RoadmapItemDto {
  id: string
  key: string
  title: string
  itemTypeId: string
  stateId: string
  category: StateCategory
  startDate: string | null
  endDate: string | null
  releaseId: string | null
  parentId: string | null
}

export interface RoadmapDto {
  levelId: string
  items: RoadmapItemDto[]
  dependencies: { fromItemId: string; toItemId: string }[]
  releases: { id: string; name: string; targetDate: string | null; state: ReleaseState }[]
}

/** The decimal and long fields of this module's responses, written as strings by the backend (`withNumbers`). `value` is left out: a query group's value is text. Query charts add it (reports.service). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set([
  'average', 'capacityHours', 'committed', 'completed', 'completedWork', 'hoursPerDay', 'ideal', 'originalWork',
  'p50', 'p85', 'p95', 'remaining', 'remainingWork', 'scope', 'sizeBytes', 'storyPoints',
  'sums', 'total', 'totalCapacityHours', 'totalRemainingWork', 'totalStoryPoints',
])
