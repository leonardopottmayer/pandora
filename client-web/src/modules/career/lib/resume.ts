import type {
  AchievementDto, AchievementLanguage, CompanyDto, CredentialDto, DocumentContent, PositionDto, ProfileDto, ProjectDto, ResumeSectionKind, RuleSet,
  TechnologyCategory, TechnologyDto,
} from '../models'
import { byRecency } from './career'

/**
 * The words a resume prints, in the document's language (not the app's): a resume in English stays in English for a
 * user who reads Pandora in Portuguese.
 */
export const RESUME_WORDS: Record<AchievementLanguage, Record<ResumeSectionKind | 'summary' | 'present' | TechnologyCategory, string>> = {
  'pt-BR': {
    summary: 'Resumo', experience: 'Experiência', skills: 'Competências', education: 'Formação', text: '', present: 'atual',
    language: 'Linguagens', framework: 'Frameworks', database: 'Bancos de dados', cloud: 'Nuvem', tool: 'Ferramentas', practice: 'Práticas', other: 'Outros',
  },
  en: {
    summary: 'Summary', experience: 'Experience', skills: 'Skills', education: 'Education', text: '', present: 'Present',
    language: 'Languages', framework: 'Frameworks', database: 'Databases', cloud: 'Cloud', tool: 'Tools', practice: 'Practices', other: 'Other',
  },
}

const CATEGORY_ORDER: TechnologyCategory[] = ['language', 'framework', 'database', 'cloud', 'tool', 'practice', 'other']

/** "03/2022 – 05/2024", or "03/2022 – Present" while open. */
export function periodText(start: string | null, end: string | null, language: AchievementLanguage): string {
  const month = (d: string) => `${d.slice(5, 7)}/${d.slice(0, 4)}`
  if (!start) return end ? month(end) : ''
  return `${month(start)} – ${end ? month(end) : RESUME_WORDS[language].present}`
}

/** A metric, a digit, a percent or a currency: the same test the backend runs for `require_metric`. */
export const hasNumber = (text: string) => /\d|%|R\$|US\$|\$|€|£/.test(text)

export interface ResumeSources {
  profile: ProfileDto | undefined
  positions: PositionDto[]
  companies: CompanyDto[]
  achievements: AchievementDto[]
  technologies: TechnologyDto[]
  credentials: CredentialDto[]
  projects: ProjectDto[]
}

/** The achievements a position offers, best first for the rules: the right format, then with a number, then newest. */
export function rankAchievements(achievements: AchievementDto[], rules: RuleSet | null): AchievementDto[] {
  const score = (a: AchievementDto) =>
    (rules && rules.achievementFormat !== 'any' && a.format !== rules.achievementFormat ? 2 : 0) + (rules?.requireMetric && !hasNumber(a.text) ? 1 : 0)
  return [...achievements].sort((a, b) => score(a) - score(b) || b.createdAt.localeCompare(a.createdAt))
}

/**
 * A first resume to edit (spec §9.2): the profile header, positions newest first with their best achievements (up to the
 * profile's maximum), skills grouped by category, and the credentials. The user picks, reorders and edits from here.
 */
export function assembleResume(s: ResumeSources, rules: RuleSet | null, language: AchievementLanguage): DocumentContent {
  const company = (id: string) => s.companies.find((c) => c.id === id)?.name ?? ''
  const max = rules?.maxAchievementsPerPosition ?? 4
  const contacts = [
    s.profile?.email && { label: 'Email', value: s.profile.email },
    s.profile?.phone && { label: language === 'en' ? 'Phone' : 'Telefone', value: s.profile.phone },
    s.profile?.location && { label: language === 'en' ? 'Location' : 'Local', value: s.profile.location },
    ...(s.profile?.links ?? []).map((l) => ({ label: l.label, value: l.url })),
  ].filter((c): c is { label: string; value: string } => !!c)

  const used = s.technologies.filter((t) => t.positionIds.length + t.projectIds.length > 0)
  const groups = CATEGORY_ORDER.map((c) => ({
    label: RESUME_WORDS[language][c],
    items: used.filter((t) => t.category === c).sort((a, b) => b.months - a.months).map((t) => t.name),
  })).filter((g) => g.items.length > 0)

  return {
    header: { fullName: s.profile?.fullName ?? '', headline: s.profile?.headline ?? '', contacts },
    summary: '',
    sections: [
      {
        kind: 'experience',
        items: [...s.positions].sort(byRecency).map((p) => ({
          positionId: p.id, title: p.title, company: company(p.companyId), period: periodText(p.startDate, p.endDate, language),
          bullets: rankAchievements(s.achievements.filter((a) => a.positionId === p.id), rules).slice(0, max)
            .map((a) => ({ achievementId: a.id, text: a.text })),
        })),
      },
      { kind: 'skills', groups },
      {
        kind: 'education',
        items: s.credentials.map((c) => ({
          credentialId: c.id, title: c.level ? `${c.title} (${c.level})` : c.title, institution: c.institution ?? '',
          period: periodText(c.startDate, c.endDate, language),
        })),
      },
    ],
  }
}

/** A4 at 96 dpi, less the print margins (12 mm each side): how tall one printed page of content is. */
export const PAGE_HEIGHT_PX = ((297 - 24) * 96) / 25.4

/** How many printed pages content of this height fills; nothing rendered yet is zero. */
export const pagesFor = (heightPx: number) => (heightPx > 0 ? Math.ceil(heightPx / PAGE_HEIGHT_PX) : 0)
