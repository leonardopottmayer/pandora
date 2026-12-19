import { apiClient } from '@/lib/api/client'
import { withNumbers } from '@/lib/api/numbers'
import {
  NUMBER_FIELDS, type CompanyDto, type CompanyRequest, type CredentialDto, type CredentialRequest, type LogEntryDto, type LogEntryFilter,
  type LogEntryRequest, type PositionDto, type PositionRequest, type ProfileDto, type ProfileRequest, type ProjectDto, type ProjectRequest,
  type SalaryDto, type SalaryRequest, type TechnologyCategory, type TechnologyDto, type DraftDto, type ImportDto, type AchievementDto, type AchievementRequest,
  type AchievementProposalDto, type WriteAchievementRequest, type RuleProfileDto, type RuleProfileRequest, type DocumentDto,
  type DocumentRequest, type DocumentContent, type DocumentWarning, type RuleSet, type GenerateDocumentRequest, type RefineDocumentRequest,
  type GeneratedDocumentDto,
} from '../models'

const BASE = '/api/v1.0/career'

export async function getProfile(): Promise<ProfileDto> {
  return (await apiClient.get<ProfileDto>(`${BASE}/profile`)).data
}

export async function updateProfile(body: ProfileRequest): Promise<ProfileDto> {
  return (await apiClient.put<ProfileDto>(`${BASE}/profile`, body)).data
}

/** The list, create, update and delete calls of one resource. */
function crud<T, R, C = R>(path: string, parse: (data: unknown) => unknown = (d) => d) {
  return {
    list: async (params?: object) => parse((await apiClient.get<T[]>(`${BASE}/${path}`, { params })).data) as T[],
    create: async (body: C) => parse((await apiClient.post<T>(`${BASE}/${path}`, body)).data) as T,
    update: async (id: string, body: R) => parse((await apiClient.put<T>(`${BASE}/${path}/${id}`, body)).data) as T,
    remove: async (id: string) => {
      await apiClient.delete(`${BASE}/${path}/${id}`)
    },
  }
}

export const companies = crud<CompanyDto, CompanyRequest>('companies')
export const positions = crud<PositionDto, PositionRequest>('positions')
export const salaries = crud<SalaryDto, Omit<SalaryRequest, 'positionId'>, SalaryRequest>('salaries', (d) => withNumbers(d, NUMBER_FIELDS))
export const projects = crud<ProjectDto, ProjectRequest>('projects')
export const technologies = crud<TechnologyDto, { name: string; category: TechnologyCategory }, { name: string; category?: TechnologyCategory }>('technologies')
export const logEntries = crud<LogEntryDto, LogEntryRequest & { occurredOn: string }, LogEntryRequest>('log-entries')
export const credentials = crud<CredentialDto, CredentialRequest>('credentials')
export const achievements = crud<AchievementDto, AchievementRequest>('achievements')
export const ruleProfiles = crud<RuleProfileDto, RuleProfileRequest>('rule-profiles')
export const documents = crud<DocumentDto, DocumentRequest>('documents')

/** The rule checks Pandora runs on content; the page count is checked here, after rendering. */
/** "Generate with AI": a resume from the records; nothing is saved. */
export async function generateDocument(body: GenerateDocumentRequest): Promise<GeneratedDocumentDto> {
  return (await apiClient.post<GeneratedDocumentDto>(`${BASE}/documents/generate`, body)).data
}

/** "Refine": the AI applies an instruction to the content; nothing is saved. */
export async function refineDocument(body: RefineDocumentRequest): Promise<GeneratedDocumentDto> {
  return (await apiClient.post<GeneratedDocumentDto>(`${BASE}/documents/refine`, body)).data
}

export async function checkDocument(content: DocumentContent, rules: RuleSet): Promise<DocumentWarning[]> {
  return (await apiClient.post<DocumentWarning[]>(`${BASE}/documents/check`, { content, rules })).data
}

/** "Write with AI": a proposal from log entries, a project and notes; nothing is saved. */
export async function writeAchievement(body: WriteAchievementRequest): Promise<AchievementProposalDto> {
  return (await apiClient.post<AchievementProposalDto>(`${BASE}/achievements/write`, body)).data
}

export const listLogEntries = (filter: LogEntryFilter) => logEntries.list(filter)

export const imports = {
  list: async () => (await apiClient.get<ImportDto[]>(`${BASE}/imports`)).data,
  fromText: async (text: string) => (await apiClient.post<ImportDto>(`${BASE}/imports/text`, { text })).data,
  fromFile: async (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return (await apiClient.post<ImportDto>(`${BASE}/imports/file`, form)).data
  },
}

export const drafts = {
  /** The pending drafts, or every draft of one import. */
  list: async (importId?: string) => (await apiClient.get<DraftDto[]>(`${BASE}/drafts`, { params: { importId } })).data,
  update: async (id: string, payload: DraftDto['payload']) => (await apiClient.put<DraftDto>(`${BASE}/drafts/${id}`, payload)).data,
  approve: async (id: string) => (await apiClient.post<DraftDto>(`${BASE}/drafts/${id}/approve`)).data,
  merge: async (id: string, targetId: string | null) => (await apiClient.post<DraftDto>(`${BASE}/drafts/${id}/merge`, { targetId })).data,
  reject: async (id: string) => (await apiClient.post<DraftDto>(`${BASE}/drafts/${id}/reject`)).data,
  approveImport: async (importId: string) => (await apiClient.post<DraftDto[]>(`${BASE}/drafts/approve-import/${importId}`)).data,
}
