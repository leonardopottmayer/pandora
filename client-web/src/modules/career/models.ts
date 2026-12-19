// Career (docs/modules/career): the facts of a working life.

export const EMPLOYMENT_TYPES = ['clt', 'pj', 'intern', 'freelance', 'other'] as const
export const WORK_MODES = ['onsite', 'hybrid', 'remote'] as const
export const SALARY_PERIODS = ['monthly', 'yearly', 'hourly'] as const
export const TECHNOLOGY_CATEGORIES = ['language', 'framework', 'database', 'cloud', 'tool', 'practice', 'other'] as const
export const LOG_ENTRY_KINDS = ['decision', 'delivery', 'learning', 'problem', 'note'] as const
export const CREDENTIAL_KINDS = ['education', 'certification', 'course', 'language', 'award'] as const

export type EmploymentType = (typeof EMPLOYMENT_TYPES)[number]
export type WorkMode = (typeof WORK_MODES)[number]
export type SalaryPeriod = (typeof SALARY_PERIODS)[number]
export type TechnologyCategory = (typeof TECHNOLOGY_CATEGORIES)[number]
export type LogEntryKind = (typeof LOG_ENTRY_KINDS)[number]
export type CredentialKind = (typeof CREDENTIAL_KINDS)[number]

export interface ProfileLink {
  label: string
  url: string
}

export interface ProfileDto {
  fullName: string | null
  headline: string | null
  email: string | null
  phone: string | null
  location: string | null
  links: ProfileLink[]
  updatedAt: string | null
}

export type ProfileRequest = Omit<ProfileDto, 'updatedAt'>

export interface CompanyDto {
  id: string
  name: string
  website: string | null
  location: string | null
  notesPageId: string | null
  createdAt: string
}

export type CompanyRequest = Omit<CompanyDto, 'id' | 'createdAt'>

export interface PositionDto {
  id: string
  companyId: string
  title: string
  employmentType: EmploymentType
  workMode: WorkMode | null
  startDate: string
  /** Null while it is the current position. */
  endDate: string | null
  summary: string | null
  notesPageId: string | null
  technologyIds: string[]
}

export type PositionRequest = Omit<PositionDto, 'id'>

export interface SalaryDto {
  id: string
  positionId: string
  effectiveFrom: string
  amount: number
  currency: string
  period: SalaryPeriod
  benefits: string | null
  note: string | null
}

export type SalaryRequest = Omit<SalaryDto, 'id'>

export interface ProjectDto {
  id: string
  /** Null for a personal project. */
  positionId: string | null
  name: string
  context: string | null
  role: string | null
  summary: string | null
  impact: string | null
  startDate: string | null
  endDate: string | null
  url: string | null
  repositoryUrl: string | null
  notesPageId: string | null
  technologyIds: string[]
}

export type ProjectRequest = Omit<ProjectDto, 'id'>

export interface TechnologyDto {
  id: string
  name: string
  category: TechnologyCategory
  /** The union of the linked positions' and projects' periods; log entries add no time. */
  months: number
  positionIds: string[]
  projectIds: string[]
  logEntries: number
}

export interface LogEntryDto {
  id: string
  occurredOn: string
  kind: LogEntryKind
  text: string
  positionId: string | null
  projectId: string | null
  technologyIds: string[]
  createdAt: string
}

/** `occurredOn` null is the user's today. */
export type LogEntryRequest = Omit<LogEntryDto, 'id' | 'createdAt' | 'occurredOn'> & { occurredOn: string | null }

export interface LogEntryFilter {
  from?: string
  to?: string
  projectId?: string
  kind?: LogEntryKind
}

export interface CredentialDto {
  id: string
  kind: CredentialKind
  title: string
  institution: string | null
  level: string | null
  startDate: string | null
  endDate: string | null
  url: string | null
  details: string | null
}

export type CredentialRequest = Omit<CredentialDto, 'id'>

/** The decimal fields of this module's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set(['amount'])

// Inbox and import (C2): drafts proposed by AI, waiting for the user.

export const DRAFT_KINDS = ['company', 'position', 'project', 'credential', 'log-entry'] as const
export type DraftKind = (typeof DRAFT_KINDS)[number]
export type DraftStatus = 'pending' | 'approved' | 'rejected' | 'merged'
export type ImportStatus = 'queued' | 'reading' | 'read' | 'failed'

export interface ImportDto {
  id: string
  source: 'file' | 'text'
  origin: 'app' | 'mcp'
  libraryFileId: string | null
  /** The start of a text import, to name it. */
  textPreview: string | null
  status: ImportStatus
  error: string | null
  createdAt: string
}

export interface CompanyDraft {
  name: string | null
  website: string | null
  location: string | null
}

/** The company is a draft of the same import (`companyRef`) or an existing one (`companyId`). */
export interface PositionDraft {
  companyRef: string | null
  companyId: string | null
  title: string | null
  employmentType: EmploymentType | null
  workMode: WorkMode | null
  startDate: string | null
  endDate: string | null
  summary: string | null
  technologies: string[] | null
}

/** A personal project has neither `positionRef` nor `positionId`. */
export interface ProjectDraft {
  positionRef: string | null
  positionId: string | null
  name: string | null
  context: string | null
  role: string | null
  summary: string | null
  impact: string | null
  startDate: string | null
  endDate: string | null
  url: string | null
  repositoryUrl: string | null
  technologies: string[] | null
}

export interface CredentialDraft {
  kind: CredentialKind | null
  title: string | null
  institution: string | null
  level: string | null
  startDate: string | null
  endDate: string | null
  url: string | null
  details: string | null
}

export interface LogEntryDraft {
  occurredOn: string | null
  kind: LogEntryKind | null
  text: string | null
  projectId: string | null
  technologies: string[] | null
}

interface DraftBase<K extends DraftKind, P> {
  id: string
  kind: K
  payload: P
  /** Its key inside the import, which children point at. */
  ref: string | null
  importId: string | null
  origin: 'import' | 'assistant'
  /** An existing record that looks like the same thing. */
  matchId: string | null
  status: DraftStatus
  resultId: string | null
  createdAt: string
}

export type DraftDto =
  | DraftBase<'company', CompanyDraft>
  | DraftBase<'position', PositionDraft>
  | DraftBase<'project', ProjectDraft>
  | DraftBase<'credential', CredentialDraft>
  | DraftBase<'log-entry', LogEntryDraft>

// Achievements (C3): one delivery written well.

export const ACHIEVEMENT_FORMATS = ['star', 'xyz', 'free'] as const
export const ACHIEVEMENT_LANGUAGES = ['pt-BR', 'en'] as const
export type AchievementFormat = (typeof ACHIEVEMENT_FORMATS)[number]
export type AchievementLanguage = (typeof ACHIEVEMENT_LANGUAGES)[number]

/** STAR uses situation, task, action and result; XYZ uses result (X), metric (Y) and action (Z); free only the text. */
export interface AchievementDto {
  id: string
  positionId: string | null
  projectId: string | null
  title: string
  format: AchievementFormat
  situation: string | null
  task: string | null
  action: string | null
  result: string | null
  metric: string | null
  /** The finished resume bullet. */
  text: string
  language: AchievementLanguage
  technologyIds: string[]
  /** The log entries it was written from. */
  logEntryIds: string[]
  createdAt: string
}

export type AchievementRequest = Omit<AchievementDto, 'id' | 'createdAt'>

export interface WriteAchievementRequest {
  format: AchievementFormat
  language: AchievementLanguage
  logEntryIds: string[]
  projectId: string | null
  positionId: string | null
  notes: string | null
}

/** What "Write with AI" proposes; nothing is saved. `missing` are questions for the user. */
export interface AchievementProposalDto {
  title: string
  situation: string | null
  task: string | null
  action: string | null
  result: string | null
  metric: string | null
  text: string
  missing: string[]
}

// Rule profiles and documents (C4).

export const RULE_FORMATS = ['any', 'star', 'xyz'] as const
export type RuleFormat = (typeof RULE_FORMATS)[number]
export const DOCUMENT_KINDS = ['resume', 'linkedin', 'github'] as const
export type DocumentKind = (typeof DOCUMENT_KINDS)[number]
export const RESUME_TEMPLATES = ['classic', 'compact', 'two-column'] as const
export type ResumeTemplate = (typeof RESUME_TEMPLATES)[number]

/** Named writing rules; a document keeps a copy (`RuleSet`) of the ones it was saved with. */
export interface RuleProfileDto {
  id: string
  name: string
  language: AchievementLanguage
  maxPages: number | null
  minAchievementsPerPosition: number | null
  maxAchievementsPerPosition: number | null
  achievementFormat: RuleFormat
  requireMetric: boolean
  highlightTechnologyIds: string[]
  instructions: string | null
}

export type RuleProfileRequest = Omit<RuleProfileDto, 'id'>
export type RuleSet = Omit<RuleProfileDto, 'id'>

export interface DocumentBullet {
  /** Null when the user typed the line. */
  achievementId?: string | null
  text: string
}

export interface DocumentItem {
  positionId?: string | null
  credentialId?: string | null
  title?: string | null
  company?: string | null
  institution?: string | null
  period?: string | null
  bullets?: DocumentBullet[]
  /** A GitHub repository's description. */
  description?: string | null
}

export type ResumeSectionKind = 'experience' | 'skills' | 'education' | 'text'
/** LinkedIn: headline, about, experience (bullets are the description's lines). GitHub: readme, repositories. */
export type DocumentSectionKind = ResumeSectionKind | 'headline' | 'about' | 'readme' | 'repositories'

export interface DocumentSection {
  kind: DocumentSectionKind
  title?: string | null
  body?: string | null
  items?: DocumentItem[]
  groups?: { label: string; items: string[] }[]
}

/** The structured document the templates render (spec §5.1). Texts are copies of where they came from. */
export interface DocumentContent {
  header?: { fullName?: string | null; headline?: string | null; contacts?: { label: string; value: string }[] } | null
  summary?: string | null
  sections: DocumentSection[]
}

export interface DocumentDto {
  id: string
  kind: DocumentKind
  title: string
  note: string | null
  /** The job title or posting it targets. */
  target: string | null
  templateKey: ResumeTemplate | null
  language: AchievementLanguage
  rules: RuleSet | null
  ruleProfileId: string | null
  content: DocumentContent
  origin: 'manual' | 'ai'
  copiedFromId: string | null
  createdAt: string
  updatedAt: string | null
}

export type DocumentRequest = Pick<DocumentDto, 'kind' | 'title' | 'note' | 'target' | 'templateKey' | 'language' | 'ruleProfileId' | 'content'> & {
  copiedFromId?: string | null
  /** Only counts on create: `ai` when the content came from "Generate with AI" or "Refine". */
  origin?: 'manual' | 'ai'
}

export interface GenerateDocumentRequest {
  kind: DocumentKind
  ruleProfileId: string | null
  language: AchievementLanguage
  target: string | null
  instructions: string | null
  includeNotesPages: boolean
}

export interface RefineDocumentRequest {
  content: DocumentContent
  instruction: string
  language: AchievementLanguage
  rules: RuleSet | null
}

/** Content the AI wrote, not saved yet, and the rules it breaks. */
export interface GeneratedDocumentDto {
  content: DocumentContent
  warnings: DocumentWarning[]
}

export type DocumentWarningRule = 'achievements-per-position' | 'require-metric' | 'achievement-format' | 'highlight-technology' | 'max-pages'

/** A broken rule: what it is about (an item, a bullet, a technology) and a count when it has one. Warnings never block. */
export interface DocumentWarning {
  rule: DocumentWarningRule
  subject: string
  count: number | null
}
