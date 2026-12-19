import type { AchievementLanguage, DocumentContent, DocumentItem, RuleSet } from '../models'
import { byRecency } from './career'
import { periodText, rankAchievements, type ResumeSources } from './resume'

/** Character limits of the platforms (spec §9.4); the repository one is GitHub's. */
export const TEXT_LIMITS = { headline: 220, about: 2600, experience: 2000, repository: 350 } as const

/** A LinkedIn experience description as it is pasted: one line per bullet. */
export const descriptionText = (item: DocumentItem) => (item.bullets ?? []).map((b) => `• ${b.text}`).join('\n')

/** Back from the text box: one bullet per line, keeping the achievement a line came from by its position. */
export function bulletsFrom(text: string, item: DocumentItem) {
  return text.split('\n').map((line, i) => ({ achievementId: item.bullets?.[i]?.achievementId ?? null, text: line.replace(/^•\s?/, '') }))
}

/** First LinkedIn texts to edit: the profile headline and the positions with their best achievements. */
export function assembleLinkedIn(s: ResumeSources, rules: RuleSet | null, language: AchievementLanguage): DocumentContent {
  const company = (id: string) => s.companies.find((c) => c.id === id)?.name ?? ''
  return {
    sections: [
      { kind: 'headline', body: s.profile?.headline ?? '' },
      { kind: 'about', body: '' },
      {
        kind: 'experience',
        items: [...s.positions].sort(byRecency).map((p) => ({
          positionId: p.id, title: p.title, company: company(p.companyId), period: periodText(p.startDate, p.endDate, language),
          bullets: rankAchievements(s.achievements.filter((a) => a.positionId === p.id), rules)
            .slice(0, rules?.maxAchievementsPerPosition ?? 4).map((a) => ({ achievementId: a.id, text: a.text })),
        })),
      },
    ],
  }
}

/** A first GitHub profile: a short README and one description per project with a repository. */
export function assembleGitHub(s: ResumeSources): DocumentContent {
  const top = [...s.technologies].filter((t) => t.months > 0).sort((a, b) => b.months - a.months).slice(0, 8).map((t) => t.name)
  const readme = [
    `# ${s.profile?.fullName ?? ''}`.trim(),
    s.profile?.headline ?? '',
    top.length ? `**Stack:** ${top.join(' · ')}` : '',
    ...(s.profile?.links ?? []).map((l) => `- [${l.label}](${l.url})`),
  ].filter(Boolean).join('\n\n')
  return {
    sections: [
      { kind: 'readme', body: readme },
      {
        kind: 'repositories',
        items: s.projects.filter((p) => p.repositoryUrl).map((p) => ({
          title: p.repositoryUrl!.replace(/\/+$/, '').split('/').pop() ?? p.name, description: p.summary ?? p.impact ?? '',
        })),
      },
    ],
  }
}
