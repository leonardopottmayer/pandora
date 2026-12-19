import { apiClient } from '@/lib/api/client'
import { withNumbers } from '@/lib/api/numbers'
import {
  NUMBER_FIELDS, type CompanyDto, type CompanyRequest, type CredentialDto, type CredentialRequest, type LogEntryDto, type LogEntryFilter,
  type LogEntryRequest, type PositionDto, type PositionRequest, type ProfileDto, type ProfileRequest, type ProjectDto, type ProjectRequest,
  type SalaryDto, type SalaryRequest, type TechnologyCategory, type TechnologyDto,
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

export const listLogEntries = (filter: LogEntryFilter) => logEntries.list(filter)
