export type ProcessTemplate = 'basic' | 'agile' | 'scrum'
export type ProjectRole = 'admin' | 'member' | 'reader'
export type StateCategory = 'proposed' | 'in-progress' | 'resolved' | 'completed' | 'removed'

export const PROCESS_TEMPLATES: ProcessTemplate[] = ['basic', 'agile', 'scrum']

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
  isEnabled: boolean
  position: number
  states: StateDto[]
}

export interface ProjectDetailDto {
  project: ProjectDto
  levels: BacklogLevelDto[]
  types: ItemTypeDto[]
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
}

export type CreateItemRequest = Partial<ItemFields> & Pick<ItemFields, 'itemTypeId' | 'title'>

export interface UpdateItemRequest extends ItemFields {
  version: number
  stateId: string
}
