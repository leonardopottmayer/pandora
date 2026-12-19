import type { LogEntryFilter } from '../models'

export const careerKeys = {
  all: ['career'] as const,
  profile: () => [...careerKeys.all, 'profile'] as const,
  companies: () => [...careerKeys.all, 'companies'] as const,
  positions: () => [...careerKeys.all, 'positions'] as const,
  salaries: () => [...careerKeys.all, 'salaries'] as const,
  projects: () => [...careerKeys.all, 'projects'] as const,
  technologies: () => [...careerKeys.all, 'technologies'] as const,
  logEntries: (filter: LogEntryFilter) => [...careerKeys.all, 'log-entries', filter] as const,
  credentials: () => [...careerKeys.all, 'credentials'] as const,
  ruleProfiles: () => [...careerKeys.all, 'rule-profiles'] as const,
  documents: () => [...careerKeys.all, 'documents'] as const,
  documentCheck: (content: unknown, rules: unknown) => [...careerKeys.all, 'document-check', content, rules] as const,
  achievements: () => [...careerKeys.all, 'achievements'] as const,
  imports: () => [...careerKeys.all, 'imports'] as const,
  drafts: (importId?: string) => [...careerKeys.all, 'drafts', importId ?? null] as const,
}
