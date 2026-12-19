import { describe, expect, it } from 'vitest'
import type { AchievementDto, PositionDto, RuleSet, TechnologyDto } from '../models'
import { PAGE_HEIGHT_PX, assembleResume, pagesFor, periodText, rankAchievements } from './resume'

const achievement = (id: string, positionId: string, format: AchievementDto['format'], text: string, createdAt: string): AchievementDto => ({
  id, positionId, projectId: null, title: id, format, situation: null, task: null, action: null, result: null, metric: null, text,
  language: 'en', technologyIds: [], logEntryIds: [], createdAt,
})
const position = (id: string, startDate: string, endDate: string | null): PositionDto => ({
  id, companyId: 'c1', title: `Engineer ${id}`, employmentType: 'clt', workMode: null, startDate, endDate, summary: null, notesPageId: null, technologyIds: [],
})
const technology = (name: string, category: TechnologyDto['category'], months: number, linked = true): TechnologyDto => ({
  id: name, name, category, months, positionIds: linked ? ['p1'] : [], projectIds: [], logEntries: 0,
})
const rules: RuleSet = {
  name: 'r', language: 'en', maxPages: 1, minAchievementsPerPosition: 1, maxAchievementsPerPosition: 2, achievementFormat: 'xyz',
  requireMetric: true, highlightTechnologyIds: [], instructions: null,
}

describe('resume', () => {
  it('ranks the right format first, then a number, then the newest', () => {
    const ranked = rankAchievements([
      achievement('star-number', 'p1', 'star', 'Cut 40%', '2026-03-01'),
      achievement('xyz-plain', 'p1', 'xyz', 'Led it', '2026-04-01'),
      achievement('xyz-number-old', 'p1', 'xyz', 'Saved R$ 1 mi', '2026-01-01'),
      achievement('xyz-number-new', 'p1', 'xyz', 'Cut 2 hours', '2026-02-01'),
    ], rules)
    expect(ranked.map((a) => a.id)).toEqual(['xyz-number-new', 'xyz-number-old', 'xyz-plain', 'star-number'])
  })

  it('assembles positions newest first, the best bullets up to the maximum, and skills by category', () => {
    const content = assembleResume({
      profile: { fullName: 'Ana', headline: 'Backend', email: 'ana@example.com', phone: null, location: null, links: [], updatedAt: null },
      positions: [position('p1', '2019-01-01', '2021-12-31'), position('p2', '2022-01-01', null)],
      companies: [{ id: 'c1', name: 'Acme', website: null, location: null, notesPageId: null, createdAt: '' } as never],
      achievements: [
        achievement('a1', 'p1', 'xyz', 'Cut 40%', '2026-01-01'), achievement('a2', 'p1', 'xyz', 'Cut 10%', '2026-02-01'),
        achievement('a3', 'p1', 'xyz', 'Cut 5%', '2026-03-01'),
      ],
      technologies: [technology('C#', 'language', 60), technology('Go', 'language', 80), technology('Unused', 'tool', 0, false)],
      credentials: [],
      projects: [],
    }, rules, 'en')

    expect(content.header?.contacts).toEqual([{ label: 'Email', value: 'ana@example.com' }])
    const experience = content.sections[0].items!
    expect(experience.map((i) => i.positionId)).toEqual(['p2', 'p1'])
    expect(experience[0].period).toBe('01/2022 – Present')
    expect(experience[1].bullets!.map((b) => b.achievementId)).toEqual(['a3', 'a2'])
    expect(content.sections[1].groups).toEqual([{ label: 'Languages', items: ['Go', 'C#'] }])
  })

  it('counts printed pages from the rendered height', () => {
    expect(pagesFor(0)).toBe(0)
    expect(pagesFor(PAGE_HEIGHT_PX)).toBe(1)
    expect(pagesFor(PAGE_HEIGHT_PX + 1)).toBe(2)
    expect(periodText(null, null, 'pt-BR')).toBe('')
    expect(periodText('2020-03-01', null, 'pt-BR')).toBe('03/2020 – atual')
  })
})
